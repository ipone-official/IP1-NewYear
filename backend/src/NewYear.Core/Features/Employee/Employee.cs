using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;

namespace NewYear.Core.Features.Employee;

public sealed class EmployeeRow
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? SamAccount { get; set; }
    public string? Email { get; set; }
    public string? Company { get; set; }
    public string? Department { get; set; }
    public string Source { get; set; } = "";
    public bool InSource { get; set; }
    public bool IsActive { get; set; }
    public string? Site { get; set; }
    public string? SiteFrom { get; set; }
    public string? SiteNote { get; set; }
    public DateTime? CheckinAt { get; set; }
    public string? CheckinMethod { get; set; }
    public int TotalRows { get; set; }
}

public sealed record EmployeeQuery(
    string? Keyword, string? Site, string? Department, int? EventId, bool? CheckedIn, bool? IsActive,
    int Page = 1, int PageSize = 50);

public sealed record EmployeeCreate(
    [Required, MaxLength(10)] string EmpCode,
    [Required, MaxLength(200)] string FullName,
    [MaxLength(200)] string? Department,
    [MaxLength(200)] string? Email,
    string? Site);

/// <summary>Site = null คือใช้ค่าของแผนก</summary>
public sealed record EmployeeUpdate(bool IsActive, string? Site, [MaxLength(500)] string? Note);

public sealed class SyncResult
{
    public int SourceCount { get; set; }
    public int Inserted { get; set; }
    public int Updated { get; set; }
    public int Missing { get; set; }
}

public sealed class DeptSiteDto
{
    public string Department { get; set; } = "";
    public int EmpCount { get; set; }
    public int OverrideCount { get; set; }
    public string? Site { get; set; }
    public string? SuggestSite { get; set; }
    public string? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public sealed record DeptSiteSave(string Department, string? Site);

/// <summary>Site: FAC / HQ / NONE หรือ DEPT (กลับไปใช้ค่าของแผนก)</summary>
public sealed record EmpSiteSave(string EmpCode, string Site);

public sealed class EmpSiteResult
{
    public int Affected { get; set; }
    public int NotFound { get; set; }
    public string? NotFoundCodes { get; set; }
}

public sealed class LoginUser
{
    public string? EmpCode { get; set; }
    public string FullName { get; set; } = "";
    public string? SamAccount { get; set; }
    public string? Email { get; set; }
    public string? Department { get; set; }
    public string? Site { get; set; }
    public bool IsActive { get; set; }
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
}

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeRow>> ListAsync(EmployeeQuery q, CancellationToken ct);
    Task CreateAsync(EmployeeCreate body, string user, CancellationToken ct);
    Task UpdateAsync(string empCode, EmployeeUpdate body, string user, CancellationToken ct);
    Task<SyncResult> SyncAsync(string user, CancellationToken ct);
    Task<IReadOnlyList<DeptSiteDto>> DeptListAsync(CancellationToken ct);
    Task<int> DeptSaveAsync(IReadOnlyList<DeptSiteSave> items, string user, CancellationToken ct);
    Task<EmpSiteResult> EmpSiteSaveAsync(IReadOnlyList<EmpSiteSave> items, string user, CancellationToken ct);
    Task<LoginUser?> LoginAsync(string? samAccount, string? empCode, CancellationToken ct);
    Task<MeRow?> MeAsync(string empCode, CancellationToken ct);
}

public sealed class EmployeeService(IEmployeeRepository repo)
{
    public async Task<PagedResult<EmployeeRow>> ListAsync(EmployeeQuery q, CancellationToken ct)
    {
        q = q with { Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 5000), Keyword = Clean(q.Keyword), Site = Clean(q.Site) };
        var rows = await repo.ListAsync(q, ct);
        return new PagedResult<EmployeeRow>(rows, rows.FirstOrDefault()?.TotalRows ?? 0, q.Page, q.PageSize);
    }

    public Task CreateAsync(EmployeeCreate b, string user, CancellationToken ct)
    {
        CheckSite(b.Site);
        return repo.CreateAsync(b with { EmpCode = b.EmpCode.Trim(), FullName = b.FullName.Trim() }, user, ct);
    }

    public Task UpdateAsync(string empCode, EmployeeUpdate b, string user, CancellationToken ct)
    {
        CheckSite(b.Site);
        return repo.UpdateAsync(empCode, b with { Site = Clean(b.Site) }, user, ct);
    }

    public Task<SyncResult> SyncAsync(string user, CancellationToken ct) => repo.SyncAsync(user, ct);

    public Task<IReadOnlyList<DeptSiteDto>> DeptListAsync(CancellationToken ct) => repo.DeptListAsync(ct);

    public Task<int> DeptSaveAsync(IReadOnlyList<DeptSiteSave> items, string user, CancellationToken ct)
    {
        if (items.Count == 0) throw new AppException("ไม่มีรายการที่จะบันทึก");
        foreach (var i in items) CheckSite(i.Site);
        return repo.DeptSaveAsync(items, user, ct);
    }

    public Task<EmpSiteResult> EmpSiteSaveAsync(IReadOnlyList<EmpSiteSave> items, string user, CancellationToken ct)
    {
        if (items.Count == 0) throw new AppException("ไม่มีรายการที่จะบันทึก");
        if (items.Count > 20000) throw new AppException("รายการมากเกินไป (สูงสุด 20,000)");
        foreach (var i in items)
            if (i.Site != "DEPT") CheckSite(i.Site);
        return repo.EmpSiteSaveAsync(items, user, ct);
    }

    private static void CheckSite(string? site)
    {
        if (!string.IsNullOrWhiteSpace(site) && !Sites.All.Contains(site)) throw new AppException("ฝั่งไม่ถูกต้อง");
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
