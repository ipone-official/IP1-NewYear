using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using NewYear.Core.Features.Auth;
using NewYear.Core.Features.Qr;

namespace NewYear.Infrastructure.Auth;

public static class ClaimNames
{
    public const string EmpCode = "emp";
    public const string FullName = "fullName";
}

public sealed class TokenService(IConfiguration config) : ITokenService
{
    public string Create(AuthUser user)
    {
        var jwt = config.GetSection("Jwt");
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, user.UserName),
            new(ClaimNames.FullName, user.FullName),
        };
        if (user.EmpCode is not null) claims.Add(new Claim(ClaimNames.EmpCode, user.EmpCode));
        claims.AddRange(user.Roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Key"]!));
        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"], audience: jwt["Audience"], claims: claims,
            expires: DateTime.UtcNow.AddMinutes(jwt.GetValue("ExpireMinutes", 2880)),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

/// <summary>
/// token = base64url(payload) + "." + base64url(HMAC-SHA256 16 ไบต์แรก)
/// payload: "P|emp", "C|drawId", "R|eventId|slot", "L|emp|expUnix"
/// </summary>
public sealed class QrTokenService(IConfiguration config) : IQrTokenService
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(config["Qr:Secret"] ?? throw new InvalidOperationException("Qr:Secret"));
    public int RotateSeconds { get; } = Math.Max(10, config.GetValue("Qr:RotateSeconds", 30));

    public string PersonalToken(string empCode) => Sign($"P|{empCode}");
    public string ClaimToken(int drawId) => Sign($"C|{drawId}");
    public string RotatingToken(int eventId, DateTimeOffset now) => Sign($"R|{eventId}|{now.ToUnixTimeSeconds() / RotateSeconds}");
    public string MagicLinkToken(string empCode, DateTimeOffset expires) => Sign($"L|{empCode}|{expires.ToUnixTimeSeconds()}");

    // แบบสั้นสำหรับ SMS (ข้อความยิ่งยาวยิ่งเสียเครดิต): วันหมดอายุนับเป็นวัน, ลายเซ็น 9 ไบต์ (72 บิต พอสำหรับลิงก์ส่วนตัว)
    public string ShortLinkToken(string empCode, DateTimeOffset expires)
    {
        var bytes = Encoding.UTF8.GetBytes($"S|{empCode}|{expires.ToUnixTimeSeconds() / 86400}");
        return $"{Base64UrlEncoder.Encode(bytes)}.{Base64UrlEncoder.Encode(Mac(bytes)[..ShortMac])}";
    }
    private const int ShortMac = 9;

    public QrToken? Read(string? token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        // รองรับกรณีสแกนได้ทั้ง URL (…?t=xxx)
        var q = token.IndexOf("t=", StringComparison.Ordinal);
        if (token.StartsWith("http", StringComparison.OrdinalIgnoreCase) && q > 0) token = Uri.UnescapeDataString(token[(q + 2)..].Split('&')[0]);

        var dot = token.IndexOf('.');
        if (dot <= 0) return null;
        try
        {
            var payloadBytes = Base64UrlEncoder.DecodeBytes(token[..dot]);
            var sig = Base64UrlEncoder.DecodeBytes(token[(dot + 1)..]);
            var parts = Encoding.UTF8.GetString(payloadBytes).Split('|');
            if (sig.Length == ShortMac && parts[0] == "S" && parts.Length == 3)
            {
                if (!CryptographicOperations.FixedTimeEquals(sig, Mac(payloadBytes)[..ShortMac])) return null;
                return new QrToken('L', parts[1], long.Parse(parts[2]) * 86400 + 86399);
            }
            if (!CryptographicOperations.FixedTimeEquals(sig, Mac(payloadBytes))) return null;

            return parts[0] switch
            {
                "P" when parts.Length == 2 => new QrToken('P', parts[1], 0),
                "C" when parts.Length == 2 => new QrToken('C', parts[1], long.Parse(parts[1])),
                "R" when parts.Length == 3 => new QrToken('R', parts[1], long.Parse(parts[2])),
                "L" when parts.Length == 3 => new QrToken('L', parts[1], long.Parse(parts[2])),
                _ => null
            };
        }
        catch (Exception) { return null; }
    }

    private string Sign(string payload)
    {
        var bytes = Encoding.UTF8.GetBytes(payload);
        return $"{Base64UrlEncoder.Encode(bytes)}.{Base64UrlEncoder.Encode(Mac(bytes))}";
    }

    private byte[] Mac(byte[] data) => HMACSHA256.HashData(_key, data)[..16];
}
