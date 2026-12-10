using NewYear.Core.Common;
using NewYear.Core.Features.Employee;
using NewYear.Core.Features.Event;

namespace NewYear.Core.Features.Auth;

public sealed class MailBatchDto
{
    public int BatchId { get; set; }
    public string? Site { get; set; }
    public string Channel { get; set; } = Channels.Email;
    public int Total { get; set; }
    public int NoEmail { get; set; }
    public int Skipped { get; set; }
    public string Status { get; set; } = "";
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    public int Sent { get; set; }
    public int Failed { get; set; }
    public int Pending { get; set; }
    public int Canceled { get; set; }
    public DateTime? LastSentAt { get; set; }
    /// <summary>วินาทีที่คาดว่าจะส่งที่เหลือเสร็จ (คำนวณจากโควตาต่อนาที)</summary>
    public int EtaSeconds { get; set; }
    public IReadOnlyList<MailFailedDto> FailedList { get; set; } = [];
}

public sealed class MailFailedDto
{
    public string EmpCode { get; set; } = "";
    public string? FullName { get; set; }
    public string Email { get; set; } = "";
    public string? LastError { get; set; }
    public int Attempts { get; set; }
}

/// <summary>คิว 1 ฉบับที่หยิบมาส่ง (มีข้อมูลพนักงานพอทำอีเมล)</summary>
public sealed class MailQueueItem
{
    public int QueueId { get; set; }
    public int BatchId { get; set; }
    public string Email { get; set; } = "";
    public string EmpCode { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Department { get; set; }
    public string? Company { get; set; }
    public string? Site { get; set; }
    public bool IsActive { get; set; }
}

public interface IMailQueueRepository
{
    Task<int> CreateBatchAsync(string site, string channel, string user, CancellationToken ct);
    Task<MailBatchDto?> GetBatchAsync(int? batchId, string? site, string channel, CancellationToken ct);
    Task<IReadOnlyList<MailFailedDto>> FailedAsync(int batchId, CancellationToken ct);
    Task<int> UpdateBatchAsync(int batchId, string action, string user, CancellationToken ct);
    Task<MailQueueItem?> NextAsync(string channel, CancellationToken ct);
    Task MarkAsync(int queueId, string status, string? error, CancellationToken ct);
}

/// <summary>ปลุกงานเบื้องหลังให้เริ่มส่งทันทีเมื่อมีรอบใหม่ (ไม่ต้องรอรอบตรวจคิว)</summary>
public sealed class MailQueueSignal
{
    private readonly Dictionary<string, SemaphoreSlim> _s = new() { [Channels.Email] = new(0, 1), [Channels.Sms] = new(0, 1) };
    public void Wake(string channel) { var s = _s[channel]; if (s.CurrentCount == 0) try { s.Release(); } catch (SemaphoreFullException) { } }
    public void WakeAll() { foreach (var c in _s.Keys) Wake(c); }
    public Task WaitAsync(string channel, TimeSpan timeout, CancellationToken ct) => _s[channel].WaitAsync(timeout, ct);
}

public sealed class MailQueueService(IMailQueueRepository repo, IEventRepository events, LinkService links, IMailSender mail, ISmsSender sms, MailQueueSignal signal)
{
    public const int PerMinuteDefault = 28;
    public const int SmsPerMinuteDefault = 120;

    public async Task<MailBatchDto> StartAsync(string site, string channel, string user, int perMinute, CancellationToken ct)
    {
        if (channel == Channels.Sms && !sms.IsConfigured) throw new AppException("ยังไม่ได้ตั้งค่าการส่ง SMS (Sms) ใน appsettings");
        if (channel == Channels.Email && !mail.IsConfigured) throw new AppException("ยังไม่ได้ตั้งค่าการส่งอีเมล (Graph) ใน appsettings");
        if (site is not ("FAC" or "HQ")) throw new AppException("เลือกฝั่งให้ถูกต้อง");
        var id = await repo.CreateBatchAsync(site, channel, user, ct);
        signal.Wake(channel);
        return (await GetAsync(id, null, channel, perMinute, ct))!;
    }

    public async Task<MailBatchDto?> GetAsync(int? batchId, string? site, string channel, int perMinute, CancellationToken ct)
    {
        var b = await repo.GetBatchAsync(batchId, site, channel, ct);
        if (b is null) return null;
        b.EtaSeconds = b.Pending == 0 ? 0 : (int)Math.Ceiling(b.Pending * 60.0 / Math.Max(1, perMinute));
        if (b.Failed > 0) b.FailedList = await repo.FailedAsync(b.BatchId, ct);
        return b;
    }

    public async Task<MailBatchDto?> ActAsync(int batchId, string action, string user, Func<string, int> rate, CancellationToken ct)
    {
        await repo.UpdateBatchAsync(batchId, action, user, ct);
        if (action == "RETRY") signal.WakeAll();
        var b = await repo.GetBatchAsync(batchId, null, Channels.Email, ct);
        return b is null ? null : await GetAsync(batchId, null, b.Channel, rate(b.Channel), ct);
    }

    /// <summary>ส่งคิวถัดไป 1 ฉบับ คืน false ถ้าคิวว่าง</summary>
    public async Task<bool> SendNextAsync(string channel, string publicUrl, int days, string? smsTemplate, CancellationToken ct)
    {
        if (channel == Channels.Sms ? !sms.IsConfigured : !mail.IsConfigured) return false;
        var q = await repo.NextAsync(channel, ct);
        if (q is null) return false;

        try
        {
            var emp = new EmployeeRow { EmpCode = q.EmpCode, FullName = q.FullName, Department = q.Department, Site = q.Site, Email = q.Email, IsActive = q.IsActive };
            if (channel == Channels.Sms)
                await sms.SendAsync(q.Email.Trim(), await links.SmsMessageAsync(smsTemplate, emp, publicUrl, days, ct), ct);
            else
            {
                var ev = LinkService.PickEvent(await events.ListAsync(null, ct), q.Site);
                var html = LinkMail.Build(emp, ev, links.BuildLink(q.EmpCode, publicUrl, days), DateTime.Today.AddDays(days));
                await mail.SendAsync(q.Email.Trim(), LinkMail.Subject(ev), html, ct);
            }
            await repo.MarkAsync(q.QueueId, "SENT", null, CancellationToken.None);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // API กำลังปิด: คิวนี้ค้างเป็น SENDING แล้วจะกลับมาส่งใหม่เองใน 10 นาที
            throw;
        }
        catch (Exception ex)
        {
            var msg = ex.Message.Length > 480 ? ex.Message[..480] : ex.Message;
            await repo.MarkAsync(q.QueueId, "FAILED", msg, CancellationToken.None);
        }
        return true;
    }
}
