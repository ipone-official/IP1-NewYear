using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using NewYear.Core.Features.Auth;

namespace NewYear.Infrastructure.Auth;

/// <summary>
/// HMAC-SHA256 ของเลขบัตรประชาชน ด้วยกุญแจ Auth:CitizenKey (base64 อย่างน้อย 32 ไบต์)
/// กุญแจต้องเหมือนกันทุกเครื่องที่ใช้ฐานข้อมูลเดียวกัน ถ้าเปลี่ยนกุญแจ ต้องให้ HR นำเข้าเลขบัตรใหม่ทั้งหมด
/// </summary>
public sealed class CitizenHasher : ICitizenHasher
{
    private readonly byte[] _key;

    public CitizenHasher(IConfiguration config)
    {
        var raw = config["Auth:CitizenKey"];
        if (string.IsNullOrWhiteSpace(raw)) throw new InvalidOperationException("ยังไม่ได้ตั้งค่า Auth:CitizenKey ใน appsettings");
        _key = Convert.FromBase64String(raw);
        if (_key.Length < 32) throw new InvalidOperationException("Auth:CitizenKey ต้องยาวอย่างน้อย 32 ไบต์");
    }

    public byte[] Hash(string citizenId) => HMACSHA256.HashData(_key, Encoding.ASCII.GetBytes(citizenId));
}

/// <summary>ผิดครบ MaxFails ครั้งภายในช่วงเวลา จะถูกล็อก LockMinutes นาที (นับแยกตามรหัสพนักงาน)</summary>
public sealed class LoginThrottle(IMemoryCache cache, IConfiguration config) : ILoginThrottle
{
    private int MaxFails => config.GetValue("Auth:MaxFails", 5);
    private int LockMinutes => config.GetValue("Auth:LockMinutes", 10);

    private sealed class Entry { public int Fails; public DateTimeOffset? Until; }

    public int? LockedMinutes(string key)
    {
        if (!cache.TryGetValue(key, out Entry? e) || e?.Until is not { } until) return null;
        var left = until - DateTimeOffset.UtcNow;
        return left > TimeSpan.Zero ? (int)Math.Ceiling(left.TotalMinutes) : null;
    }

    public void Fail(string key)
    {
        var e = cache.GetOrCreate(key, x => { x.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(LockMinutes); return new Entry(); })!;
        lock (e)
        {
            e.Fails++;
            if (e.Fails >= MaxFails)
            {
                e.Until = DateTimeOffset.UtcNow.AddMinutes(LockMinutes);
                e.Fails = 0;
                cache.Set(key, e, e.Until.Value);
            }
        }
    }

    public void Reset(string key) => cache.Remove(key);
}
