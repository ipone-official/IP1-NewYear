using NewYear.Core.Features.Auth;
using System.Text.Json;
using NewYear.Core.Common;
using NewYear.Core.Features.AppUser;
using NewYear.Core.Features.Checkin;
using NewYear.Core.Features.Draw;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;
using NewYear.Infrastructure.Data;

namespace NewYear.Infrastructure.Repositories;

public sealed class EventRepository(ISqlExecutor db) : IEventRepository
{
    public Task<IReadOnlyList<EventDto>> ListAsync(int? eventId, CancellationToken ct) =>
        db.QueryAsync<EventDto>("dbo.sp_get_Event", new { EventId = eventId }, ct);

    public async Task<int> CreateAsync(EventSave b, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<int>("dbo.sp_create_Event",
            new { b.EventCode, b.EventName, b.Site, b.EventYear, EventDate = b.EventDate?.Date, b.Venue, b.Status, CreatedBy = user }, ct);

    public Task UpdateAsync(int eventId, EventSave b, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_Event",
            new { EventId = eventId, b.EventName, b.Site, b.EventYear, EventDate = b.EventDate?.Date, b.Venue, b.Status, UpdatedBy = user }, ct);

    public async Task<CheckinStatDto> StatAsync(int eventId, CancellationToken ct) =>
        await db.QueryFirstAsync<CheckinStatDto>("dbo.sp_get_CheckinStat", new { EventId = eventId }, ct) ?? new CheckinStatDto();

    public Task<IReadOnlyList<CheckinDeptDto>> DeptAsync(int eventId, CancellationToken ct) =>
        db.QueryAsync<CheckinDeptDto>("dbo.sp_get_CheckinDept", new { EventId = eventId }, ct);

    public Task<IReadOnlyList<CheckinRecentDto>> RecentAsync(int eventId, int top, CancellationToken ct) =>
        db.QueryAsync<CheckinRecentDto>("dbo.sp_get_CheckinRecent", new { EventId = eventId, Top = top }, ct);
}

public sealed class EmployeeRepository(ISqlExecutor db) : IEmployeeRepository
{
    public Task<IReadOnlyList<EmployeeRow>> ListAsync(EmployeeQuery q, CancellationToken ct) =>
        db.QueryAsync<EmployeeRow>("dbo.sp_get_Employee",
            new { q.Keyword, q.Site, q.Department, q.EventId, q.CheckedIn, q.IsActive, q.Page, q.PageSize }, ct);

    public Task CreateAsync(EmployeeSave b, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_create_Employee", new
        {
            b.EmpCode, b.FullName, b.Department, b.Email, b.Phone, b.CitizenHash, b.CitizenLast4, b.Site, CreatedBy = user
        }, ct);

    public Task UpdateAsync(EmployeeSave b, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_Employee", new
        {
            b.EmpCode, b.FullName, b.Department, b.Email, b.Phone, b.CitizenHash, b.CitizenLast4, b.Site, b.IsActive, UpdatedBy = user
        }, ct);

    public async Task<ImportResult> ImportAsync(string json, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<ImportResult>("dbo.sp_import_Employee", new { Json = json, UpdatedBy = user }, ct) ?? new ImportResult();

    public async Task<EmpSiteResult> EmpSiteSaveAsync(IReadOnlyList<EmpSiteSave> items, string user, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(items.Select(i => new { empCode = i.EmpCode, site = i.Site }));
        return await db.QueryFirstAsync<EmpSiteResult>("dbo.sp_update_EmpSite", new { Json = json, UpdatedBy = user }, ct) ?? new EmpSiteResult();
    }

    public Task<LoginUser?> LoginAsync(string empCode, CancellationToken ct) =>
        db.QueryFirstAsync<LoginUser>("dbo.sp_get_EmployeeLogin", new { EmpCode = empCode }, ct);

    public async Task<string> ShortLinkAsync(string empCode, string newCode, DateTime expiresAt, CancellationToken ct) =>
        (await db.QueryFirstAsync<string>("dbo.sp_create_ShortLink", new { EmpCode = empCode, Code = newCode, ExpiresAt = expiresAt }, ct))!;

    public Task<ShortLinkRow?> GetShortLinkAsync(string code, CancellationToken ct) =>
        db.QueryFirstAsync<ShortLinkRow>("dbo.sp_get_ShortLink", new { Code = code }, ct);

    public Task<MeRow?> MeAsync(string empCode, CancellationToken ct) =>
        db.QueryFirstAsync<MeRow>("dbo.sp_get_Me", new { EmpCode = empCode }, ct);
}

public sealed class CheckinRepository(ISqlExecutor db) : ICheckinRepository
{
    public async Task<CheckinResult> CreateAsync(int eventId, string empCode, string method, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<CheckinResult>("dbo.sp_create_Checkin",
            new { EventId = eventId, EmpCode = empCode, Method = method, CreatedBy = user }, ct)
        ?? throw new AppException("เช็คอินไม่สำเร็จ");

    public Task DeleteAsync(int eventId, string empCode, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_delete_Checkin", new { EventId = eventId, EmpCode = empCode, UpdatedBy = user }, ct);
}

public sealed class DrawRepository(ISqlExecutor db) : IDrawRepository
{
    public Task<IReadOnlyList<PrizeDto>> PrizeListAsync(int eventId, string? prizeType, CancellationToken ct) =>
        db.QueryAsync<PrizeDto>("dbo.sp_get_Prize", new { EventId = eventId, PrizeType = prizeType }, ct);

    public async Task<int> PrizeCreateAsync(PrizeCreate b, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<int>("dbo.sp_create_Prize", new { b.EventId, b.PrizeType, b.PrizeName, b.Qty, b.SortOrder, CreatedBy = user }, ct);

    public Task PrizeUpdateAsync(int prizeId, PrizeUpdate b, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_Prize", new { PrizeId = prizeId, b.PrizeName, b.Qty, b.SortOrder, UpdatedBy = user }, ct);

    public Task PrizeDeleteAsync(int prizeId, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_delete_Prize", new { PrizeId = prizeId, UpdatedBy = user }, ct);

    public Task<IReadOnlyList<DrawDto>> DrawAsync(DrawRequest b, string user, CancellationToken ct) =>
        db.QueryAsync<DrawDto>("dbo.sp_create_Draw", new { b.EventId, b.PrizeId, b.Count, CreatedBy = user }, ct);

    public Task<IReadOnlyList<DrawManualCheckDto>> ManualCheckAsync(int eventId, int prizeId, string empCodes, CancellationToken ct) =>
        db.QueryAsync<DrawManualCheckDto>("dbo.sp_get_DrawManualCheck", new { EventId = eventId, PrizeId = prizeId, EmpCodes = empCodes }, ct);

    public Task<IReadOnlyList<DrawDto>> ManualSaveAsync(int eventId, int prizeId, string empCodes, bool force, string user, CancellationToken ct) =>
        db.QueryAsync<DrawDto>("dbo.sp_create_DrawManual", new { EventId = eventId, PrizeId = prizeId, EmpCodes = empCodes, Force = force, CreatedBy = user }, ct);

    public Task<IReadOnlyList<DrawDto>> ListAsync(DrawQuery q, CancellationToken ct) =>
        db.QueryAsync<DrawDto>("dbo.sp_get_Draw",
            new { q.EventId, q.DrawId, q.PrizeType, q.PrizeId, q.Status, q.Keyword, q.BatchNo, q.ExcludeGift, q.Page, q.PageSize }, ct);

    public async Task<DrawDto> VoidAsync(int drawId, string reason, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<DrawDto>("dbo.sp_update_DrawVoid", new { DrawId = drawId, Reason = reason, UpdatedBy = user }, ct)
        ?? throw new AppException("ไม่พบผลรางวัล", 404);

    public async Task<DrawDto> ClaimAsync(int drawId, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<DrawDto>("dbo.sp_update_DrawClaim", new { DrawId = drawId, UpdatedBy = user }, ct)
        ?? throw new AppException("ไม่พบผลรางวัล", 404);

    public Task<IReadOnlyList<PoolName>> PoolAsync(int eventId, CancellationToken ct) =>
        db.QueryAsync<PoolName>("dbo.sp_get_DrawPool", new { EventId = eventId }, ct);

    public Task<IReadOnlyList<MyDrawDto>> MyAsync(string empCode, CancellationToken ct) =>
        db.QueryAsync<MyDrawDto>("dbo.sp_get_MyDraw", new { EmpCode = empCode }, ct);

    public async Task<GiftSpinRow> GiftSpinAsync(int eventId, string empCode, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<GiftSpinRow>("dbo.sp_create_GiftSpin", new { EventId = eventId, EmpCode = empCode, CreatedBy = user }, ct)
        ?? throw new AppException("ไม่พบพนักงาน", 404);

    public async Task<BackfillResult> GiftBackfillAsync(int eventId, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<BackfillResult>("dbo.sp_create_DrawGiftBackfill", new { EventId = eventId, CreatedBy = user }, ct) ?? new BackfillResult();
}

public sealed class AppUserRepository(ISqlExecutor db) : IAppUserRepository
{
    public Task<IReadOnlyList<AppUserDto>> ListAsync(CancellationToken ct) =>
        db.QueryAsync<AppUserDto>("dbo.sp_get_AppUser", null, ct);

    public Task SaveAsync(AppUserSave b, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_AppUser", new { b.UserName, b.Role, UpdatedBy = user }, ct);

    public Task CreateAccountAsync(AppAccountCreate b, string passwordHash, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_create_AppAccount", new { b.UserName, b.FullName, b.Role, PasswordHash = passwordHash, CreatedBy = user }, ct);

    public Task SetPasswordAsync(string userName, string passwordHash, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_AppAccountPassword", new { UserName = userName, PasswordHash = passwordHash, UpdatedBy = user }, ct);

    public Task<AppAccountLogin?> AccountLoginAsync(string userName, CancellationToken ct) =>
        db.QueryFirstAsync<AppAccountLogin>("dbo.sp_get_AppAccountLogin", new { UserName = userName }, ct);

    public Task DeleteAsync(string userName, string user, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_delete_AppUser", new { UserName = userName, UpdatedBy = user }, ct);

    public Task<IReadOnlyList<AuditLogDto>> AuditAsync(AuditQuery q, CancellationToken ct) =>
        db.QueryAsync<AuditLogDto>("dbo.sp_get_AuditLog", new { q.EventId, q.Keyword, q.Page, q.PageSize }, ct);
}

public sealed class MailQueueRepository(ISqlExecutor db) : IMailQueueRepository
{
    public async Task<int> CreateBatchAsync(string site, string channel, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<int>("dbo.sp_create_MailBatch", new { Site = site, CreatedBy = user, Channel = channel }, ct);

    public Task<MailBatchDto?> GetBatchAsync(int? batchId, string? site, string channel, CancellationToken ct) =>
        db.QueryFirstAsync<MailBatchDto>("dbo.sp_get_MailBatch", new { BatchId = batchId, Site = site, Channel = channel }, ct);

    public Task<IReadOnlyList<MailFailedDto>> FailedAsync(int batchId, CancellationToken ct) =>
        db.QueryAsync<MailFailedDto>("dbo.sp_get_MailQueueFailed", new { BatchId = batchId }, ct);

    public async Task<int> UpdateBatchAsync(int batchId, string action, string user, CancellationToken ct) =>
        await db.QueryFirstAsync<int>("dbo.sp_update_MailBatch", new { BatchId = batchId, Action = action, UpdatedBy = user }, ct);

    public Task<MailQueueItem?> NextAsync(string channel, CancellationToken ct) =>
        db.QueryFirstAsync<MailQueueItem>("dbo.sp_get_MailQueueNext", new { Take = 1, Channel = channel }, ct);

    public Task MarkAsync(int queueId, string status, string? error, CancellationToken ct) =>
        db.ExecuteAsync("dbo.sp_update_MailQueue", new { QueueId = queueId, Status = status, Error = error }, ct);
}
