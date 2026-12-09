using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;

namespace NewYear.Infrastructure.Sms;

/// <summary>
/// ส่ง SMS ผ่าน ThaiBulkSMS API v2 (POST form, Basic auth = key:secret)
/// ค่าตั้งอยู่ใน section "Sms": ApiUrl, Key, Secret, Sender, Force (ค่าเริ่มต้น corporate ให้ผ่านชื่อผู้ส่ง)
/// </summary>
public sealed class ThaiBulkSmsSender(IConfiguration config) : ISmsSender
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly IConfigurationSection _s = config.GetSection("Sms");

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_s["Key"]) && !string.IsNullOrWhiteSpace(_s["Secret"]) && !string.IsNullOrWhiteSpace(_s["Sender"]);

    public async Task<decimal?> SendAsync(string msisdn, string message, CancellationToken ct)
    {
        var phone = Identity.Phone(msisdn);
        if (phone.Length != 10 || phone[0] != '0') throw new AppException("เบอร์มือถือไม่ถูกต้อง");

        var form = new Dictionary<string, string>
        {
            ["msisdn"] = phone,
            ["message"] = message,
            ["sender"] = _s["Sender"]!,
            ["force"] = _s["Force"] ?? "corporate"
        };
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_s["Key"]}:{_s["Secret"]}"));
        var url = _s["ApiUrl"] ?? "https://api-v2.thaibulksms.com/sms";

        // ลองซ้ำเมื่อโดนจำกัดความถี่ (429) หรือเซิร์ฟเวอร์ไม่ว่าง (5xx)
        for (var attempt = 1; ; attempt++)
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
            using var res = await Http.SendAsync(req, ct);
            var body = await res.Content.ReadAsStringAsync(ct);

            if (res.IsSuccessStatusCode) return ReadSuccess(body);
            if (attempt < 3 && (res.StatusCode == HttpStatusCode.TooManyRequests || (int)res.StatusCode >= 500))
            {
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), ct);
                continue;
            }
            throw new InvalidOperationException(ReadError(body, res.StatusCode));
        }
    }

    // สำเร็จ: { remaining_credit, phone_number_list: [...], bad_phone_number_list: [...] }
    private static decimal? ReadSuccess(string body)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            if (root.TryGetProperty("bad_phone_number_list", out var bad) && bad.ValueKind == JsonValueKind.Array && bad.GetArrayLength() > 0)
                throw new InvalidOperationException("ผู้ให้บริการแจ้งว่าเบอร์นี้ใช้ไม่ได้");
            if (root.TryGetProperty("remaining_credit", out var c))
                return c.ValueKind == JsonValueKind.Number ? c.GetDecimal() : decimal.TryParse(c.GetString(), out var d) ? d : null;
        }
        catch (JsonException) { }
        return null;
    }

    // ผิดพลาด: { error: { code, name, description } }
    private static string ReadError(string body, HttpStatusCode status)
    {
        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var e))
            {
                var desc = e.TryGetProperty("description", out var d) ? d.ToString() : e.TryGetProperty("name", out var n) ? n.ToString() : "";
                if (!string.IsNullOrWhiteSpace(desc)) return $"SMS {(int)status}: {desc}";
            }
        }
        catch (JsonException) { }
        return $"SMS {(int)status}: {(body.Length > 200 ? body[..200] : body)}";
    }
}
