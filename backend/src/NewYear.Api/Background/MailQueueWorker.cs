using NewYear.Core.Features.Auth;

namespace NewYear.Api.Background;

/// <summary>
/// ส่งลิงก์ในคิว (T_MailQueue) ทีละฉบับ แยกสองสาย: อีเมลตามโควตา Exchange Online (Graph:PerMinute ค่าเริ่มต้น 28)
/// และ SMS (Sms:PerMinute ค่าเริ่มต้น 120) คิวอยู่ในฐานข้อมูล API รีสตาร์ทแล้วส่งต่อได้
/// หมายเหตุ IIS: ตั้ง Application Pool ให้ Start Mode = AlwaysRunning และ Idle Time-out = 0 เพื่อให้ส่งต่อแม้ไม่มีคนเปิดเว็บ
/// </summary>
public sealed class MailQueueWorker(IServiceScopeFactory scopes, MailQueueSignal signal, IConfiguration config, ILogger<MailQueueWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stop); // รอให้ API เริ่มเสร็จก่อน
        await Task.WhenAll(LoopAsync(Channels.Email, stop), LoopAsync(Channels.Sms, stop));
    }

    private async Task LoopAsync(string channel, CancellationToken stop)
    {
        while (!stop.IsCancellationRequested)
        {
            var perMinute = channel == Channels.Sms
                ? Math.Clamp(config.GetValue("Sms:PerMinute", MailQueueService.SmsPerMinuteDefault), 1, 600)
                : Math.Clamp(config.GetValue("Graph:PerMinute", MailQueueService.PerMinuteDefault), 1, 600);
            var gap = TimeSpan.FromSeconds(60.0 / perMinute);
            bool sent;
            try
            {
                using var scope = scopes.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<MailQueueService>();
                sent = await svc.SendNextAsync(channel, config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), config["Sms:Message"], stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                // ฐานข้อมูลหลุด ฯลฯ: พักแล้วลองใหม่
                log.LogError(ex, "Queue error ({Channel})", channel);
                try { await Task.Delay(TimeSpan.FromSeconds(30), stop); } catch (OperationCanceledException) { break; }
                continue;
            }

            try
            {
                if (sent) await Task.Delay(gap, stop);
                else await signal.WaitAsync(channel, TimeSpan.FromSeconds(30), stop); // คิวว่าง: รอถูกปลุก หรือตรวจใหม่ทุก 30 วินาที
            }
            catch (OperationCanceledException) { break; }
        }
    }
}
