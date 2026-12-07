using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;

namespace NewYear.Core.Features.Event;

public sealed class EventDto
{
    public int EventId { get; set; }
    public string EventCode { get; set; } = "";
    public string EventName { get; set; } = "";
    public string Site { get; set; } = "";
    public int EventYear { get; set; }
    public DateTime? EventDate { get; set; }
    public string? Venue { get; set; }
    public string Status { get; set; } = "";
}

public sealed record EventSave(
    [Required, MaxLength(20)] string EventCode,
    [Required, MaxLength(200)] string EventName,
    [Required] string Site,
    [Range(2020, 2100)] int EventYear,
    DateTime? EventDate,
    [MaxLength(200)] string? Venue,
    [Required] string Status);

public sealed class CheckinStatDto
{
    public int Eligible { get; set; }
    public int CheckedIn { get; set; }
    public int GiftTotal { get; set; }
    public int GiftClaimed { get; set; }
    public int PrizeWon { get; set; }
    public int PrizeClaimed { get; set; }
}

public sealed class CheckinDeptDto
{
    public string Department { get; set; } = "";
    public int Eligible { get; set; }
    public int CheckedIn { get; set; }
}

public sealed class CheckinRecentDto
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
    public DateTime CheckinAt { get; set; }
    public string Method { get; set; } = "";
}

public sealed record EventDashboard(CheckinStatDto Stat, IReadOnlyList<CheckinDeptDto> Departments, IReadOnlyList<CheckinRecentDto> Recent);

public interface IEventRepository
{
    Task<IReadOnlyList<EventDto>> ListAsync(int? eventId, CancellationToken ct);
    Task<int> CreateAsync(EventSave body, string user, CancellationToken ct);
    Task UpdateAsync(int eventId, EventSave body, string user, CancellationToken ct);
    Task<CheckinStatDto> StatAsync(int eventId, CancellationToken ct);
    Task<IReadOnlyList<CheckinDeptDto>> DeptAsync(int eventId, CancellationToken ct);
    Task<IReadOnlyList<CheckinRecentDto>> RecentAsync(int eventId, int top, CancellationToken ct);
}

public sealed class EventService(IEventRepository repo)
{
    public Task<IReadOnlyList<EventDto>> ListAsync(CancellationToken ct) => repo.ListAsync(null, ct);

    public async Task<EventDto> GetAsync(int eventId, CancellationToken ct) =>
        (await repo.ListAsync(eventId, ct)).FirstOrDefault() ?? throw new AppException("ไม่พบงาน", 404);

    public Task<int> CreateAsync(EventSave body, string user, CancellationToken ct)
    {
        Validate(body);
        return repo.CreateAsync(body, user, ct);
    }

    public Task UpdateAsync(int eventId, EventSave body, string user, CancellationToken ct)
    {
        Validate(body);
        return repo.UpdateAsync(eventId, body, user, ct);
    }

    public async Task<EventDashboard> DashboardAsync(int eventId, CancellationToken ct)
    {
        var stat = repo.StatAsync(eventId, ct);
        var dept = repo.DeptAsync(eventId, ct);
        var recent = repo.RecentAsync(eventId, 15, ct);
        await Task.WhenAll(stat, dept, recent);
        return new EventDashboard(stat.Result, dept.Result, recent.Result);
    }

    public Task<CheckinStatDto> StatAsync(int eventId, CancellationToken ct) => repo.StatAsync(eventId, ct);

    private static void Validate(EventSave b)
    {
        if (b.Site is not (Sites.Factory or Sites.HeadOffice)) throw new AppException("ฝั่งของงานต้องเป็นโรงงานหรือสำนักงานใหญ่");
        if (b.Status is not ("DRAFT" or "OPEN" or "CLOSED")) throw new AppException("สถานะงานไม่ถูกต้อง");
    }
}
