using System.ComponentModel.DataAnnotations;
using NewYear.Core.Common;
using NewYear.Core.Features.Qr;

namespace NewYear.Core.Features.Draw;

public static class PrizeTypes
{
    public const string Gift = "GIFT";
    public const string Lucky = "LUCKY";
    public const string Grand = "GRAND";
}

public sealed class PrizeDto
{
    public int PrizeId { get; set; }
    public int EventId { get; set; }
    public string PrizeType { get; set; } = "";
    public string PrizeName { get; set; } = "";
    public int Qty { get; set; }
    public int SortOrder { get; set; }
    public int Won { get; set; }
    public int Claimed { get; set; }
    public int Remaining { get; set; }
}

public sealed record PrizeCreate(int EventId, [Required] string PrizeType, [Required, MaxLength(200)] string PrizeName, [Range(1, 100000)] int Qty, int SortOrder);
public sealed record PrizeUpdate([Required, MaxLength(200)] string PrizeName, [Range(1, 100000)] int Qty, int SortOrder);

public sealed class DrawDto
{
    public int DrawId { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public int PrizeId { get; set; }
    public string PrizeName { get; set; } = "";
    public string PrizeType { get; set; } = "";
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
    public int BatchNo { get; set; }
    public string Status { get; set; } = "";
    public DateTime DrawnAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public string? ClaimedBy { get; set; }
    public string? VoidReason { get; set; }
    public int TotalRows { get; set; }
}

public sealed record DrawQuery(int? EventId, string? PrizeType, int? PrizeId, string? Status, string? Keyword, bool ExcludeGift = false, int Page = 1, int PageSize = 50)
{
    public int? DrawId { get; init; }
    public int? BatchNo { get; init; }
}

public sealed record DrawRequest(int EventId, int PrizeId, [Range(1, 500)] int Count);
public sealed record VoidRequest([Required, MaxLength(500)] string Reason);
public sealed record CodeRequest([Required] string Code);

public sealed class PoolName
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
}

public sealed class MyDrawDto
{
    public int DrawId { get; set; }
    public int EventId { get; set; }
    public string EventName { get; set; } = "";
    public int EventYear { get; set; }
    public string PrizeType { get; set; } = "";
    public string PrizeName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime DrawnAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public string? ClaimToken { get; set; }
}

public sealed class BackfillResult
{
    public int Assigned { get; set; }
    public int NotAssigned { get; set; }
}

/// <summary>ผลการสแกนที่จุดแจกของ: สแกน QR รับรางวัล = รับเลย, สแกน QR ประจำตัว = แสดงรายการให้กดรับ</summary>
public sealed record ClaimScanResult(DrawDto? Claimed, IReadOnlyList<DrawDto> Pending, string? EmpCode);

public interface IDrawRepository
{
    Task<IReadOnlyList<PrizeDto>> PrizeListAsync(int eventId, string? prizeType, CancellationToken ct);
    Task<int> PrizeCreateAsync(PrizeCreate b, string user, CancellationToken ct);
    Task PrizeUpdateAsync(int prizeId, PrizeUpdate b, string user, CancellationToken ct);
    Task PrizeDeleteAsync(int prizeId, string user, CancellationToken ct);

    Task<IReadOnlyList<DrawDto>> DrawAsync(DrawRequest b, string user, CancellationToken ct);
    Task<IReadOnlyList<DrawDto>> ListAsync(DrawQuery q, CancellationToken ct);
    Task<DrawDto> VoidAsync(int drawId, string reason, string user, CancellationToken ct);
    Task<DrawDto> ClaimAsync(int drawId, string user, CancellationToken ct);
    Task<IReadOnlyList<PoolName>> PoolAsync(int eventId, CancellationToken ct);
    Task<IReadOnlyList<MyDrawDto>> MyAsync(string empCode, CancellationToken ct);
    Task<BackfillResult> GiftBackfillAsync(int eventId, string user, CancellationToken ct);
}

public sealed class DrawService(IDrawRepository repo, IQrTokenService qr, IRealtime realtime)
{
    public Task<IReadOnlyList<PrizeDto>> PrizeListAsync(int eventId, string? type, CancellationToken ct) =>
        repo.PrizeListAsync(eventId, string.IsNullOrWhiteSpace(type) ? null : type, ct);

    public async Task<int> PrizeCreateAsync(PrizeCreate b, string user, CancellationToken ct)
    {
        if (b.PrizeType is not (PrizeTypes.Gift or PrizeTypes.Lucky or PrizeTypes.Grand)) throw new AppException("ประเภทรางวัลไม่ถูกต้อง");
        var id = await repo.PrizeCreateAsync(b with { PrizeName = b.PrizeName.Trim() }, user, ct);
        await realtime.SendAsync(b.EventId, "prize", new { });
        return id;
    }

    public async Task PrizeUpdateAsync(int eventId, int prizeId, PrizeUpdate b, string user, CancellationToken ct)
    {
        await repo.PrizeUpdateAsync(prizeId, b with { PrizeName = b.PrizeName.Trim() }, user, ct);
        await realtime.SendAsync(eventId, "prize", new { });
    }

    public async Task PrizeDeleteAsync(int eventId, int prizeId, string user, CancellationToken ct)
    {
        await repo.PrizeDeleteAsync(prizeId, user, ct);
        await realtime.SendAsync(eventId, "prize", new { });
    }

    public async Task<IReadOnlyList<DrawDto>> DrawAsync(DrawRequest b, string user, CancellationToken ct)
    {
        var winners = await repo.DrawAsync(b, user, ct);
        await realtime.SendAsync(b.EventId, "draw", new
        {
            batchNo = winners.FirstOrDefault()?.BatchNo,
            prizeName = winners.FirstOrDefault()?.PrizeName,
            prizeType = winners.FirstOrDefault()?.PrizeType,
            winners = winners.Select(w => new { w.DrawId, w.EmpCode, w.FullName, w.Department })
        });
        return winners;
    }

    public async Task<PagedResult<DrawDto>> ListAsync(DrawQuery q, CancellationToken ct)
    {
        q = q with { Page = Math.Max(1, q.Page), PageSize = Math.Clamp(q.PageSize, 1, 5000),
                     Keyword = string.IsNullOrWhiteSpace(q.Keyword) ? null : q.Keyword.Trim(),
                     Status = string.IsNullOrWhiteSpace(q.Status) ? null : q.Status,
                     PrizeType = string.IsNullOrWhiteSpace(q.PrizeType) ? null : q.PrizeType };
        var rows = await repo.ListAsync(q, ct);
        return new PagedResult<DrawDto>(rows, rows.FirstOrDefault()?.TotalRows ?? 0, q.Page, q.PageSize);
    }

    public async Task<DrawDto> VoidAsync(int drawId, string reason, string user, CancellationToken ct)
    {
        var d = await repo.VoidAsync(drawId, reason.Trim(), user, ct);
        await realtime.SendAsync(d.EventId, "drawVoid", new { d.DrawId, d.EmpCode, d.PrizeName });
        return d;
    }

    public async Task<DrawDto> ClaimAsync(int drawId, string user, CancellationToken ct)
    {
        var d = await repo.ClaimAsync(drawId, user, ct);
        await realtime.SendAsync(d.EventId, "claim", new { d.DrawId, d.EmpCode, d.FullName, d.PrizeName, d.PrizeType });
        return d;
    }

    /// <summary>สแกนที่จุดแจกของ</summary>
    public async Task<ClaimScanResult> ClaimScanAsync(int eventId, string code, string user, CancellationToken ct)
    {
        var t = qr.Read(code.Trim());
        if (t?.Kind == 'C')
        {
            var found = (await repo.ListAsync(new DrawQuery(null, null, null, null, null) { DrawId = (int)t.Number }, ct)).FirstOrDefault()
                        ?? throw new AppException("ไม่พบรางวัลนี้", 404);
            if (found.EventId != eventId) throw new AppException($"รางวัลนี้เป็นของ{found.EventName} ไม่ใช่งานนี้");
            var d = await ClaimAsync(found.DrawId, user, ct);
            return new ClaimScanResult(d, [], d.EmpCode);
        }

        string? empCode = t?.Kind == 'P' ? t.Value : null;
        if (empCode is null && code.Trim().Length == 6 && code.Trim().All(char.IsDigit)) empCode = code.Trim();
        if (empCode is null) throw new AppException("QR นี้ไม่ใช่ของระบบงานปีใหม่");

        var list = await repo.ListAsync(new DrawQuery(eventId, null, null, "WON", empCode, PageSize: 100), ct);
        return new ClaimScanResult(null, list.Where(x => x.EmpCode == empCode).ToList(), empCode);
    }

    public Task<IReadOnlyList<PoolName>> PoolAsync(int eventId, CancellationToken ct) => repo.PoolAsync(eventId, ct);

    public async Task<IReadOnlyList<MyDrawDto>> MyAsync(string empCode, CancellationToken ct)
    {
        var rows = await repo.MyAsync(empCode, ct);
        foreach (var r in rows.Where(r => r.Status == "WON")) r.ClaimToken = qr.ClaimToken(r.DrawId);
        return rows;
    }

    public async Task<BackfillResult> GiftBackfillAsync(int eventId, string user, CancellationToken ct)
    {
        var r = await repo.GiftBackfillAsync(eventId, user, ct);
        await realtime.SendAsync(eventId, "gift", new { r.Assigned });
        return r;
    }
}
