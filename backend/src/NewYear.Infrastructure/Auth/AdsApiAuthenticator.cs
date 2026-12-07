using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;

namespace NewYear.Infrastructure.Auth;

/// <summary>
/// ตรวจรหัสผ่าน AD ผ่าน AdsControl API ของบริษัท (AdApi:BaseUrl)
/// POST Authentication {username,password} -> 2xx = ผ่าน, 401 = ผิด
/// POST GetUser {username} -> samAccount, empId (ใช้หาพนักงานในระบบ)
/// </summary>
public sealed class AdsApiAuthenticator(IConfiguration config, ILogger<AdsApiAuthenticator> log) : IAdAuthenticator
{
    private static readonly HttpClient Http = new();

    public async Task<AdIdentity?> ValidateAsync(string username, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password)) return null;
        var baseUrl = config["AdApi:BaseUrl"]!.TrimEnd('/');
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(config.GetValue("AdApi:TimeoutSeconds", 15)));

        HttpResponseMessage res;
        try
        {
            res = await Http.PostAsJsonAsync($"{baseUrl}/Authentication", new { username, password }, cts.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is OperationCanceledException && !ct.IsCancellationRequested))
        {
            log.LogError(ex, "AD API unreachable at {Url}", baseUrl);
            throw new AppException("ติดต่อ AD ไม่ได้ กรุณาลองใหม่ หรือแจ้งผู้ดูแลระบบ", 503);
        }

        using (res)
        {
            if (res.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest or HttpStatusCode.NotFound) return null;
            if (!res.IsSuccessStatusCode)
            {
                log.LogError("AD API Authentication returned {Status}", (int)res.StatusCode);
                throw new AppException("ติดต่อ AD ไม่ได้ กรุณาลองใหม่ หรือแจ้งผู้ดูแลระบบ", 503);
            }
        }

        // ข้อมูลผู้ใช้: ถ้าดึงไม่ได้ก็ยังเข้าได้ด้วยชื่อที่พิมพ์มา
        try
        {
            using var u = await Http.PostAsJsonAsync($"{baseUrl}/GetUser", new { username }, cts.Token);
            if (u.IsSuccessStatusCode && await u.Content.ReadFromJsonAsync<AdsUser>(cts.Token) is { } a)
                return new AdIdentity((string.IsNullOrWhiteSpace(a.SamAccount) ? username : a.SamAccount).ToLowerInvariant(),
                                      string.IsNullOrWhiteSpace(a.EmpId) ? null : a.EmpId.Trim());
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(ex, "AD API GetUser failed for {User}", username);
        }
        return new AdIdentity(username.ToLowerInvariant(), null);
    }

    private sealed record AdsUser([property: JsonPropertyName("samAccount")] string? SamAccount,
                                  [property: JsonPropertyName("empId")] string? EmpId);
}
