using NewYear.Core.Features.Auth;

namespace NewYear.Api.Background;

/// <summary>
/// ส่งอีเมลในคิว (T_MailQueue) ทีละฉบับตามโควตา Exchange Online (~30 ฉบับ/นาที/กล่องเมล)
/// ตั้งความเร็วได้ที่ Graph:PerMinute (ค่าเริ่มต้น 28) คิวอยู่ในฐานข้อมูล API รีสตาร์ทแล้วส่งต่อได้
/// หมายเหตุ IIS: ตั้ง Application Pool ให้ Start Mode = AlwaysRunning และ Idle Time-out = 0 เพื่อให้ส่งต่อแม้ไม่มีคนเปิดเว็บ
/// </summary>
public sealed class MailQueueWorker(IServiceScopeFactory scopes, MailQueueSignal signal, IConfiguration config, ILogger<MailQueueWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        await Task.Delay(TimeSpan.FromSeconds(5), stop); // รอให้ API เริ่มเสร็จก่อน
        while (!stop.IsCancellationRequested)
        {
            var perMinute = Math.Clamp(config.GetValue("Graph:PerMinute", MailQueueService.PerMinuteDefault), 1, 600);
            var gap = TimeSpan.FromSeconds(60.0 / perMinute);
            bool sent;
            try
            {
                using var scope = scopes.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<MailQueueService>();
                sent = await svc.SendNextAsync(config["App:PublicUrl"]!, config.GetValue("App:MagicLinkDays", 60), stop);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                // ฐานข้อมูลหลุด ฯลฯ: พักแล้วลองใหม่
                log.LogError(ex, "Mail queue error");
                await Task.Delay(TimeSpan.FromSeconds(30), stop);
                continue;
            }

            try
            {
                if (sent) await Task.Delay(gap, stop);
                else await signal.WaitAsync(TimeSpan.FromSeconds(30), stop); // คิวว่าง: รอถูกปลุก หรือตรวจใหม่ทุก 30 วินาที
            }
            catch (OperationCanceledException) { break; }
        }
    }
}
