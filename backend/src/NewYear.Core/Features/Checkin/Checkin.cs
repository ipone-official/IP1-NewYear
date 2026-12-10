using NewYear.Core.Common;
using NewYear.Core.Features.Event;
using NewYear.Core.Features.Qr;

namespace NewYear.Core.Features.Checkin;

public static class CheckinMethods
{
    public const string Scan = "SCAN";
    public const string Self = "SELF";
    public const string Manual = "MANUAL";
    public const string Kiosk = "KIOSK";
}

public sealed class CheckinResult
{
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
    public DateTime CheckinAt { get; set; }
    public string Method { get; set; } = "";
    public bool AlreadyCheckedIn { get; set; }
    public string? GiftName { get; set; }
    public bool GiftAssigned { get; set; }
    /// <summary>มีสิทธิ์กดสุ่มของขวัญ (ยังไม่ได้สุ่ม และของยังเหลือ)</summary>
    public bool GiftRight { get; set; }
}

/// <summary>Kiosk = สแกนจากเครื่องสแกนที่ตู้หน้างาน (บันทึกวิธีเช็คอินเป็น KIOSK)</summary>
public sealed record ScanRequest(int EventId, string Code, bool Kiosk = false);
public sealed record ManualRequest(int EventId, string EmpCode);
public sealed record SelfRequest(string Token);

public sealed record RotatingQr(string Url, int ExpiresIn);

public interface ICheckinRepository
{
    Task<CheckinResult> CreateAsync(int eventId, string empCode, string method, string user, CancellationToken ct);
    Task DeleteAsync(int eventId, string empCode, string user, CancellationToken ct);
}

public sealed class CheckinService(ICheckinRepository repo, IEventRepository events, IQrTokenService qr, IRealtime realtime)
{
    /// <summary>Staff สแกน QR ประจำตัวพนักงาน</summary>
    public Task<CheckinResult> ScanAsync(ScanRequest r, string user, CancellationToken ct)
    {
        var t = qr.Read(r.Code?.Trim());
        if (t?.Kind != 'P') throw new AppException("QR หรือบาร์โค้ดนี้ไม่ใช่บัตรประจำตัวพนักงาน");
        return DoAsync(r.EventId, t.Value, r.Kiosk ? CheckinMethods.Kiosk : CheckinMethods.Scan, user, ct);
    }

    /// <summary>Staff ค้นชื่อแล้วกดเช็คอินให้ (คนไม่มีมือถือ)</summary>
    public Task<CheckinResult> ManualAsync(ManualRequest r, string user, CancellationToken ct) =>
        DoAsync(r.EventId, r.EmpCode.Trim(), CheckinMethods.Manual, user, ct);

    /// <summary>พนักงานสแกน QR บนจอหน้างานด้วยมือถือตัวเอง</summary>
    public Task<CheckinResult> SelfAsync(SelfRequest r, CurrentUser me, CancellationToken ct)
    {
        if (me.EmpCode is null) throw new AppException("บัญชีนี้ไม่ใช่พนักงาน เช็คอินเองไม่ได้", 403);
        var t = qr.Read(r.Token?.Trim());
        if (t?.Kind != 'R' || !int.TryParse(t.Value, out var eventId)) throw new AppException("QR ไม่ถูกต้อง กรุณาสแกนจากจอหน้างาน");

        var currentSlot = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / qr.RotateSeconds;
        if (t.Number < currentSlot - 2 || t.Number > currentSlot + 1)
            throw new AppException("QR หมดอายุแล้ว กรุณาสแกนใหม่จากจอหน้างาน");

        return DoAsync(eventId, me.EmpCode, CheckinMethods.Self, me.UserName, ct);
    }

    public async Task CancelAsync(int eventId, string empCode, string user, CancellationToken ct)
    {
        await repo.DeleteAsync(eventId, empCode, user, ct);
        var stat = await events.StatAsync(eventId, ct);
        await realtime.SendAsync(eventId, "checkinCancel", new { empCode, stat });
    }

    public RotatingQr RotatingQr(int eventId, string publicUrl)
    {
        var now = DateTimeOffset.UtcNow;
        var token = qr.RotatingToken(eventId, now);
        var left = qr.RotateSeconds - (int)(now.ToUnixTimeSeconds() % qr.RotateSeconds);
        return new RotatingQr($"{publicUrl.TrimEnd('/')}/checkin?t={Uri.EscapeDataString(token)}", left);
    }

    private async Task<CheckinResult> DoAsync(int eventId, string empCode, string method, string user, CancellationToken ct)
    {
        var r = await repo.CreateAsync(eventId, empCode, method, user, ct);
        if (!r.AlreadyCheckedIn)
        {
            var stat = await events.StatAsync(eventId, ct);
            await realtime.SendAsync(eventId, "checkin", new
            {
                r.EmpCode, r.FullName, r.Department, r.CheckinAt, r.Method, r.GiftName, stat
            });
        }
        return r;
    }
}
