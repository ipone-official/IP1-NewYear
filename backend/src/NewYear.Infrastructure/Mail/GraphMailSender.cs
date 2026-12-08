using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;

namespace NewYear.Infrastructure.Mail;

/// <summary>
/// ส่งอีเมลผ่าน Microsoft Graph (app-only, client credentials)
/// ต้องการสิทธิ์ Application "Mail.Send" ใน Entra ID และกล่องเมลผู้ส่งจริง (Graph:From)
/// ค่าตั้งอยู่ใน section "Graph": TenantId, ClientId, ClientSecret, From
/// </summary>
public sealed class GraphMailSender(IConfiguration config) : IMailSender
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly IConfigurationSection _s = config.GetSection("Graph");
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _token;
    private DateTimeOffset _tokenExpires;

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_s["TenantId"]) && !string.IsNullOrWhiteSpace(_s["ClientId"]) &&
        !string.IsNullOrWhiteSpace(_s["ClientSecret"]) && !string.IsNullOrWhiteSpace(_s["From"]);

    public async Task SendAsync(string to, string subject, string html, CancellationToken ct)
    {
        var body = new
        {
            message = new
            {
                subject,
                // ชื่อที่แสดงของผู้ส่ง (Graph:FromName) ถ้าไม่ตั้งจะใช้ชื่อของกล่องเมล
                from = new { emailAddress = new { address = _s["From"], name = _s["FromName"] ?? "" } },
                body = new { contentType = "HTML", content = html },
                toRecipients = new[] { new { emailAddress = new { address = to } } }
            },
            saveToSentItems = false
        };
        var url = $"https://graph.microsoft.com/v1.0/users/{Uri.EscapeDataString(_s["From"]!)}/sendMail";

        // ลองซ้ำเมื่อโดนจำกัดความถี่ (429) หรือเซิร์ฟเวอร์ไม่ว่าง (503/504)
        for (var attempt = 1; ; attempt++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = JsonContent.Create(body) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync(ct));
            using var res = await Http.SendAsync(req, ct);
            if (res.IsSuccessStatusCode) return;

            var retry = res.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable or HttpStatusCode.GatewayTimeout;
            if (retry && attempt < 4)
            {
                var wait = res.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(2 * attempt);
                await Task.Delay(wait, ct);
                continue;
            }
            if (res.StatusCode == HttpStatusCode.Unauthorized) _token = null;
            throw new InvalidOperationException($"Graph sendMail {(int)res.StatusCode}: {await ErrorText(res, ct)}");
        }
    }

    private async Task<string> TokenAsync(CancellationToken ct)
    {
        if (_token is not null && DateTimeOffset.UtcNow < _tokenExpires) return _token;
        await _tokenLock.WaitAsync(ct);
        try
        {
            if (_token is not null && DateTimeOffset.UtcNow < _tokenExpires) return _token;
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _s["ClientId"]!,
                ["client_secret"] = _s["ClientSecret"]!,
                ["scope"] = "https://graph.microsoft.com/.default",
                ["grant_type"] = "client_credentials"
            });
            using var res = await Http.PostAsync($"https://login.microsoftonline.com/{_s["TenantId"]}/oauth2/v2.0/token", form, ct);
            if (!res.IsSuccessStatusCode)
                throw new AppException($"ขอสิทธิ์ส่งอีเมลจาก Microsoft ไม่ได้ ({(int)res.StatusCode}) ตรวจค่า Graph ใน appsettings", 502);

            using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
            _token = doc.RootElement.GetProperty("access_token").GetString();
            var seconds = doc.RootElement.TryGetProperty("expires_in", out var e) ? e.GetInt32() : 3599;
            _tokenExpires = DateTimeOffset.UtcNow.AddSeconds(seconds - 300); // ต่ออายุก่อนหมด 5 นาที
            return _token!;
        }
        finally { _tokenLock.Release(); }
    }

    private static async Task<string> ErrorText(HttpResponseMessage res, CancellationToken ct)
    {
        var text = await res.Content.ReadAsStringAsync(ct);
        try
        {
            using var doc = JsonDocument.Parse(text);
            return doc.RootElement.GetProperty("error").GetProperty("message").GetString() ?? text;
        }
        catch (JsonException) { return text.Length > 300 ? text[..300] : text; }
    }
}
