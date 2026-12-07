using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NewYear.Core.Common;

namespace NewYear.Api.Hubs;

/// <summary>ทุกจอที่เปิดงานเดียวกันเข้ากลุ่ม event-{id} แล้วรับข้อความ "update" { type, data }</summary>
[Authorize]
public sealed class EventHub : Hub
{
    public Task Join(int eventId) => Groups.AddToGroupAsync(Context.ConnectionId, Group(eventId));
    public Task Leave(int eventId) => Groups.RemoveFromGroupAsync(Context.ConnectionId, Group(eventId));

    public static string Group(int eventId) => $"event-{eventId}";
}

public sealed class SignalRRealtime(IHubContext<EventHub> hub, ILogger<SignalRRealtime> log) : IRealtime
{
    public async Task SendAsync(int eventId, string type, object payload)
    {
        try { await hub.Clients.Group(EventHub.Group(eventId)).SendAsync("update", new { type, data = payload }); }
        catch (Exception ex) { log.LogWarning(ex, "realtime send failed {Type}", type); } // ไม่ให้งานหลักล้มเพราะ realtime
    }
}
