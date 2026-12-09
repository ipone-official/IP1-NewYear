using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;

namespace NewYear.Core.Features.AppUser;

public sealed class AppUserDto
{
    public string UserName { get; set; } = "";
    public string Role { get; set; } = "";
    public string? EmpCode { get; set; }
    public string? FullName { get; set; }
    public string? Department { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>UserName = รหัสพนักงาน</summary>
public sealed record AppUserSave([Required, MaxLength(10)] string UserName, [Required] string Role);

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
    Task DeleteAsync(string userName, string user, CancellationToken ct);
    Task<IReadOnlyList<AuditLogDto>> AuditAsync(AuditQuery q, CancellationToken ct);
}

public sealed class AppUserService(IAppUserRepository repo)
{
    public Task<IReadOnlyList<AppUserDto>> ListAsync(CancellationToken ct) => repo.ListAsync(ct);

    public Task SaveAsync(AppUserSave b, string user, CancellationToken ct)
    {
        if (b.Role is not (Roles.Admin or Roles.Staff)) throw new AppException("สิทธิ์ต้องเป็น ADMIN หรือ STAFF");
        return repo.SaveAsync(b with { UserName = NewYear.Core.Features.Auth.Identity.EmpCode(b.UserName) }, user, ct);
    }

    public Task DeleteAsync(string userName, string user, CancellationToken ct) => repo.DeleteAsync(userName, user, ct);

    public async Task<PagedResult<AuditLogDto>> AuditAsync(AuditQuery q, CancellationToken ct)
    {
        q = q with { Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 500), Keyword = string.IsNullOrWhiteSpace(q.Keyword) ? null : q.Keyword.Trim() };
        var rows = await repo.AuditAsync(q, ct);
        return new PagedResult<AuditLogDto>(rows, rows.FirstOrDefault()?.TotalRows ?? 0, q.Page, q.PageSize);
    }
}
