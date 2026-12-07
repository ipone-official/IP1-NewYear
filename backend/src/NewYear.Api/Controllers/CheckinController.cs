using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NewYear.Api.Extensions;
using NewYear.Core.Common;
using NewYear.Core.Features.Checkin;

namespace NewYear.Api.Controllers;

[ApiController]
[Route("api/checkin")]
[Authorize(Policy = Policies.Staff)]
public sealed class CheckinController(CheckinService service) : ControllerBase
{
    /// <summary>Staff สแกน QR ประจำตัวพนักงาน</summary>
    [HttpPost("scan")]
    public async Task<IActionResult> Scan(ScanRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ScanAsync(body, User.UserName(), ct)));

    /// <summary>Staff เช็คอินให้จากการค้นชื่อ</summary>
    [HttpPost("manual")]
    public async Task<IActionResult> Manual(ManualRequest body, CancellationToken ct) =>
        Ok(ApiResponse.Ok(await service.ManualAsync(body, User.UserName(), ct)));

    [Authorize(Policy = Policies.Admin)]
    [HttpDelete("{eventId:int}/{empCode}")]
    public async Task<IActionResult> Cancel(int eventId, string empCode, CancellationToken ct)
    {
        await service.CancelAsync(eventId, empCode, User.UserName(), ct);
        return Ok(ApiResponse.Ok(empCode, "ยกเลิกเช็คอินแล้ว"));
    }
}
