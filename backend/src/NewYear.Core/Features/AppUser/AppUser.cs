using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;

namespace NewYear.Core.Features.AppUser;

public sealed class AppUserDto
{
    public string UserName { get; set; } = "";
    public string Role { get; set; } = "";
    /// <summary>true = บัญชีเจ้าหน้าที่ (ชื่อผู้ใช้ + รหัสผ่าน ไม่ใช่พนักงาน), false = พนักงานที่ได้สิทธิ์</summary>
    public bool IsAccount { get; set; }
    public string? EmpCode { get; set; }
    public string? FullName { get; set; }
    public string? Department { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>UserName = รหัสพนักงาน หรือชื่อผู้ใช้ของบัญชีเจ้าหน้าที่ (เปลี่ยนสิทธิ์)</summary>
public sealed record AppUserSave([Required, MaxLength(30)] string UserName, [Required] string Role);

/// <summary>บัญชีเจ้าหน้าที่ แยกจากรายชื่อพนักงาน</summary>
public sealed record AppAccountCreate(
    [Required, MaxLength(30)] string UserName,
    [Required, MaxLength(200)] string FullName,
    [Required] string Role,
    [Required, MaxLength(100)] string Password);

public sealed record AppAccountPassword([Required, MaxLength(100)] string Password);

public sealed class AppAccountLogin
{
    public string UserName { get; set; } = "";
    public string? FullName { get; set; }
    public string Role { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; }
}

/// <summary>เก็บรหัสผ่านแบบ PBKDF2 (มี salt) ฐานข้อมูลไม่เห็นรหัสจริง</summary>
public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string stored);
}

public sealed class AuditLogDto
{
    public long LogId { get; set; }
    public int? EventId { get; set; }
    public string Action { get; set; } = "";
    public string? RefKey { get; set; }
    public string? Detail { get; set; }
    public string ActionBy { get; set; } = "";
    public DateTime ActionAt { get; set; }
    public int TotalRows { get; set; }
}

public sealed record AuditQuery(int? EventId, string? Keyword, int Page = 1, int PageSize = 50);

public interface IAppUserRepository
{
    Task<IReadOnlyList<AppUserDto>> ListAsync(CancellationToken ct);
    Task SaveAsync(AppUserSave b, string user, CancellationToken ct);
    Task CreateAccountAsync(AppAccountCreate b, string passwordHash, string user, CancellationToken ct);
    Task SetPasswordAsync(string userName, string passwordHash, string user, CancellationToken ct);
    Task<AppAccountLogin?> AccountLoginAsync(string userName, CancellationToken ct);
    Task DeleteAsync(string userName, string user, CancellationToken ct);
    Task<IReadOnlyList<AuditLogDto>> AuditAsync(AuditQuery q, CancellationToken ct);
}

public sealed class AppUserService(IAppUserRepository repo, IPasswordHasher hasher)
{
    public Task<IReadOnlyList<AppUserDto>> ListAsync(CancellationToken ct) => repo.ListAsync(ct);

    public Task SaveAsync(AppUserSave b, string user, CancellationToken ct)
    {
        if (b.Role is not (Roles.Admin or Roles.Staff)) throw new AppException("สิทธิ์ต้องเป็น ADMIN หรือ STAFF");
        var name = IsAccountName(b.UserName) ? AccountName(b.UserName) : NewYear.Core.Features.Auth.Identity.EmpCode(b.UserName);
        return repo.SaveAsync(b with { UserName = name }, user, ct);
    }

    /// <summary>ชื่อผู้ใช้บัญชีเจ้าหน้าที่: ขึ้นต้นด้วยตัวอักษรอังกฤษ จึงไม่ชนกับรหัสพนักงานที่เป็นตัวเลข</summary>
    public static bool IsAccountName(string? s) => !string.IsNullOrWhiteSpace(s) && char.IsAsciiLetter(s.Trim()[0]);
    public static string AccountName(string s) => s.Trim().ToLowerInvariant();

    public Task CreateAccountAsync(AppAccountCreate b, string user, CancellationToken ct)
    {
        var name = AccountName(b.UserName);
        if (!System.Text.RegularExpressions.Regex.IsMatch(name, "^[a-z][a-z0-9._-]{2,29}$"))
            throw new AppException("ชื่อผู้ใช้ต้องขึ้นต้นด้วยตัวอักษรอังกฤษ ยาว 3-30 ตัว ใช้ได้ a-z 0-9 . _ -");
        if (b.Role is not (Roles.Admin or Roles.Staff)) throw new AppException("สิทธิ์ต้องเป็น ADMIN หรือ STAFF");
        CheckPassword(name, b.Password);
        return repo.CreateAccountAsync(b with { UserName = name, FullName = b.FullName.Trim() }, hasher.Hash(b.Password), user, ct);
    }

    public Task SetPasswordAsync(string userName, string password, string user, CancellationToken ct)
    {
        var name = AccountName(userName);
        CheckPassword(name, password);
        return repo.SetPasswordAsync(name, hasher.Hash(password), user, ct);
    }

    private static void CheckPassword(string name, string password)
    {
        if (password.Length < 8) throw new AppException("รหัสผ่านต้องยาวอย่างน้อย 8 ตัว");
        if (password.Contains(name, StringComparison.OrdinalIgnoreCase)) throw new AppException("รหัสผ่านต้องไม่มีชื่อผู้ใช้อยู่ข้างใน");
    }

    public Task DeleteAsync(string userName, string user, CancellationToken ct) => repo.DeleteAsync(userName, user, ct);

    public async Task<PagedResult<AuditLogDto>> AuditAsync(AuditQuery q, CancellationToken ct)
    {
        q = q with { Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 500), Keyword = string.IsNullOrWhiteSpace(q.Keyword) ? null : q.Keyword.Trim() };
        var rows = await repo.AuditAsync(q, ct);
        return new PagedResult<AuditLogDto>(rows, rows.FirstOrDefault()?.TotalRows ?? 0, q.Page, q.PageSize);
    }
}
