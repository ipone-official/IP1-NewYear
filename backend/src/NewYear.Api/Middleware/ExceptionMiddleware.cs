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

    private static Task Write(HttpContext ctx, int status, string message)
    {
        if (ctx.Response.HasStarted) return Task.CompletedTask;
        ctx.Response.Clear();
        ctx.Response.StatusCode = status;
        return ctx.Response.WriteAsJsonAsync(ApiResponse.Fail(message));
    }
}
