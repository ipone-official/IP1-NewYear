using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using NewYear.Core.Common;
using NewYear.Core.Features.Auth;

namespace NewYear.Core.Features.Employee;

public sealed class EmployeeRow
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    /// <summary>4 ตัวท้ายของเลขบัตรประชาชน (เลขเต็มไม่ได้เก็บไว้)</summary>
    public string? CitizenLast4 { get; set; }
    public string? Department { get; set; }
    public string Source { get; set; } = "";
    public bool IsActive { get; set; }
    public string? Site { get; set; }
    public string? SiteFrom { get; set; }
    public DateTime? CheckinAt { get; set; }
    public string? CheckinMethod { get; set; }
    public int TotalRows { get; set; }
}

public sealed record EmployeeQuery(
    string? Keyword, string? Site, string? Department, int? EventId, bool? CheckedIn, bool? IsActive,
    int Page = 1, int PageSize = 50);

/// <summary>CitizenId ส่งมาเป็นเลขจริง API แปลงเป็น HMAC ก่อนบันทึก ไม่เก็บเลขเต็ม</summary>
public sealed record EmployeeCreate(
    [Required, MaxLength(10)] string EmpCode,
    [Required, MaxLength(200)] string FullName,
    [MaxLength(20)] string? CitizenId,
    [MaxLength(20)] string? Phone,
    [MaxLength(200)] string? Email,
    [MaxLength(200)] string? Department,
    string? Site);

/// <summary>CitizenId ว่าง = ไม่เปลี่ยนเลขบัตร</summary>
public sealed record EmployeeUpdate(
    [Required, MaxLength(200)] string FullName,
    [MaxLength(20)] string? CitizenId,
    [MaxLength(20)] string? Phone,
    [MaxLength(200)] string? Email,
    [MaxLength(200)] string? Department,
    string? Site,
    bool IsActive);

/// <summary>หนึ่งแถวจากไฟล์ของ HR ช่องว่าง = คงค่าเดิม</summary>
public sealed record EmployeeImportRow(int Row, string? EmpCode, string? FullName, string? CitizenId, string? Phone, string? Email, string? Department, string? Site);

public sealed class ImportResult
{
    public int Inserted { get; set; }
    public int Updated { get; set; }
}

public sealed record EmpSiteSave(string EmpCode, string Site);

public sealed class EmpSiteResult
{
    public int Affected { get; set; }
    public int NotFound { get; set; }
    public string? NotFoundCodes { get; set; }
}

public sealed class LoginUser
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Department { get; set; }
    public string? Site { get; set; }
    public bool IsActive { get; set; }
    public byte[]? CitizenHash { get; set; }
    public string? Role { get; set; }
}

public sealed class MeRow
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
    public string? Email { get; set; }
    public string? Site { get; set; }
    public bool IsActive { get; set; }
    public int? EventId { get; set; }
    public string? EventName { get; set; }
    public DateTime? EventDate { get; set; }
    public string? Venue { get; set; }
    public string? EventStatus { get; set; }
    public DateTime? CheckinAt { get; set; }
    /// <summary>เช็คอินแล้ว ยังไม่ได้สุ่มของขวัญ และของยังเหลือ</summary>
    public bool GiftRight { get; set; }
}

/// <summary>ค่าที่ส่งให้ SP (เลขบัตรเป็น hash แล้ว)</summary>
public sealed record EmployeeSave(
    string EmpCode, string FullName, string? Department, string? Email, string? Phone,
    byte[]? CitizenHash, string? CitizenLast4, string? Site, bool IsActive);

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeRow>> ListAsync(EmployeeQuery q, CancellationToken ct);
    Task CreateAsync(EmployeeSave b, string user, CancellationToken ct);
    Task UpdateAsync(EmployeeSave b, string user, CancellationToken ct);
    Task<ImportResult> ImportAsync(string json, string user, CancellationToken ct);
    Task<EmpSiteResult> EmpSiteSaveAsync(IReadOnlyList<EmpSiteSave> items, string user, CancellationToken ct);
    Task<LoginUser?> LoginAsync(string empCode, CancellationToken ct);
    Task<MeRow?> MeAsync(string empCode, CancellationToken ct);
    /// <summary>คืนรหัสลิงก์สั้นของพนักงาน (ใช้ของเดิมถ้ายังเหลืออายุเกินครึ่ง ไม่งั้นบันทึก newCode)</summary>
    Task<string> ShortLinkAsync(string empCode, string newCode, DateTime expiresAt, CancellationToken ct);
    Task<ShortLinkRow?> GetShortLinkAsync(string code, CancellationToken ct);
}

public sealed class ShortLinkRow
{
    public string EmpCode { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
}

public sealed class EmployeeService(IEmployeeRepository repo, ICitizenHasher hasher)
{
    public async Task<PagedResult<EmployeeRow>> ListAsync(EmployeeQuery q, CancellationToken ct)
    {
        q = q with { Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 5000), Keyword = Clean(q.Keyword), Site = Clean(q.Site) };
        var rows = await repo.ListAsync(q, ct);
        return new PagedResult<EmployeeRow>(rows, rows.FirstOrDefault()?.TotalRows ?? 0, q.Page, q.PageSize);
    }

    public Task CreateAsync(EmployeeCreate b, string user, CancellationToken ct)
    {
        var empCode = Identity.EmpCode(b.EmpCode);
        if (empCode.Length == 0) throw new AppException("กรุณากรอกรหัสพนักงาน");
        var (hash, last4) = Citizen(b.CitizenId, "เลขบัตรประชาชน");
        var phone = Phone(b.Phone);
        if (hash is null && phone is null) throw new AppException("ต้องมีเลขบัตรประชาชนหรือเบอร์โทรอย่างน้อยหนึ่งอย่าง ไว้ใช้เป็นรหัสผ่าน");
        return repo.CreateAsync(new EmployeeSave(empCode, b.FullName.Trim(), Clean(b.Department), Clean(b.Email), phone,
            hash, last4, SiteOf(b.Site), true), user, ct);
    }

    public Task UpdateAsync(string empCode, EmployeeUpdate b, string user, CancellationToken ct)
    {
        var (hash, last4) = Citizen(b.CitizenId, "เลขบัตรประชาชน");
        return repo.UpdateAsync(new EmployeeSave(empCode, b.FullName.Trim(), Clean(b.Department), Clean(b.Email), Phone(b.Phone),
            hash, last4, SiteOf(b.Site), b.IsActive), user, ct);
    }

    /// <summary>ตรวจทุกแถวก่อน ถ้ามีแถวผิดจะไม่บันทึกเลยสักแถว</summary>
    public Task<ImportResult> ImportAsync(IReadOnlyList<EmployeeImportRow> rows, string user, CancellationToken ct)
    {
        if (rows.Count == 0) throw new AppException("ไม่มีรายการที่จะนำเข้า");
        if (rows.Count > 20000) throw new AppException("รายการมากเกินไป (สูงสุด 20,000)");

        var errors = new List<string>();
        var items = new List<object>();
        foreach (var r in rows)
        {
            var empCode = Identity.EmpCode(r.EmpCode);
            if (empCode.Length is 0 or > 10) { errors.Add($"แถว {r.Row}: รหัสพนักงานไม่ถูกต้อง"); continue; }
            string? citizenHex = null, last4 = null, phone = null, site = null;
            try
            {
                var (hash, l4) = Citizen(r.CitizenId, "เลขบัตรประชาชน");
                citizenHex = hash is null ? null : Convert.ToHexString(hash);
                last4 = l4;
                phone = Phone(r.Phone);
                site = SiteOf(r.Site);
            }
            catch (AppException e) { errors.Add($"แถว {r.Row} ({empCode}): {e.Message}"); continue; }
            items.Add(new
            {
                empCode, fullName = Clean(r.FullName), department = Clean(r.Department), email = Clean(r.Email),
                phone, citizenHash = citizenHex, citizenLast4 = last4, site
            });
        }
        if (errors.Count > 0)
            throw new AppException($"พบข้อมูลไม่ถูกต้อง {errors.Count} แถว ยังไม่ได้บันทึก: " + string.Join(" | ", errors.Take(10)) + (errors.Count > 10 ? " ..." : ""));
        return repo.ImportAsync(JsonSerializer.Serialize(items), user, ct);
    }

    public Task<EmpSiteResult> EmpSiteSaveAsync(IReadOnlyList<EmpSiteSave> items, string user, CancellationToken ct)
    {
        if (items.Count == 0) throw new AppException("ไม่มีรายการที่จะบันทึก");
        if (items.Count > 20000) throw new AppException("รายการมากเกินไป (สูงสุด 20,000)");
        foreach (var i in items) SiteOf(i.Site);
        return repo.EmpSiteSaveAsync(items, user, ct);
    }

    private (byte[]? Hash, string? Last4) Citizen(string? value, string label)
    {
        var d = Identity.Digits(value);
        if (d.Length == 0) return (null, null);
        if (!Identity.IsCitizenId(d)) throw new AppException($"{label}ไม่ถูกต้อง (ต้องเป็นเลข 13 หลักที่ถูกต้อง)");
        return (hasher.Hash(d), d[^4..]);
    }

    private static string? Phone(string? value)
    {
        var p = Identity.Phone(value);
        if (p.Length == 0) return null;
        if (p.Length is < 9 or > 10 || p[0] != '0') throw new AppException("เบอร์โทรไม่ถูกต้อง (ใช้รูปแบบ 0xxxxxxxxx)");
        return p;
    }

    private static string? SiteOf(string? site)
    {
        var s = Clean(site)?.ToUpperInvariant();
        if (s is not null && !Sites.All.Contains(s)) throw new AppException("ฝั่งไม่ถูกต้อง (ใช้ FAC, HQ หรือ NONE)");
        return s;
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
