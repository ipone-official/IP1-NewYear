using Microsoft.Data.SqlClient;
using NewYear.Core.Common;

namespace NewYear.Api.Middleware;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> log)
{
    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await next(ctx);
        }
        catch (AppException ex)
        {
            await Write(ctx, ex.StatusCode, ex.Message);
        }
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            // ข้อความจาก THROW ใน SP (50004 = ไม่พบ, 50009 = ซ้ำ/รับไปแล้ว)
            var status = ex.Number switch { 50004 => 404, 50009 => 409, _ => 400 };
            await Write(ctx, status, ex.Message);
        }
        catch (SqlException ex) when (IsConnectError(ex))
        {
            log.LogError(ex, "Database unreachable (SQL {Number}) {Method} {Path}", ex.Number, ctx.Request.Method, ctx.Request.Path);
            await Write(ctx, 503, "ติดต่อฐานข้อมูลไม่ได้ กรุณาลองใหม่ หรือแจ้งผู้ดูแลระบบ");
        }
        catch (OperationCanceledException) when (ctx.RequestAborted.IsCancellationRequested)
        {
            // ผู้ใช้ปิดหน้าไปเอง
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Unhandled {Method} {Path}", ctx.Request.Method, ctx.Request.Path);
            await Write(ctx, 500, "เกิดข้อผิดพลาด กรุณาลองใหม่");
        }
    }

    // ต่อ SQL Server ไม่ได้: 18456 login ผิด, 4060 เปิดฐานข้อมูลไม่ได้, -2 หมดเวลา, 53/40/2/10060/10061/11001 หาเครื่องไม่เจอ/ถูกปฏิเสธ
    private static readonly HashSet<int> ConnectErrors = [18456, 18452, 4060, -2, 2, 40, 53, 64, 233, 10053, 10054, 10060, 10061, 11001];
    private static bool IsConnectError(SqlException ex) => ConnectErrors.Contains(ex.Number) || ex.Class >= 20;

    private static Task Write(HttpContext ctx, int status, string message)
    {
        if (ctx.Response.HasStarted) return Task.CompletedTask;
        ctx.Response.Clear();
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(ApiResponse.Fail(message));
    }
}
