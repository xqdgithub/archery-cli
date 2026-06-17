using Microsoft.AspNetCore.SignalR;

namespace ArcheryDisplay.Services;

public class DisplayNotificationService
{
    private readonly IHubContext<Hubs.DisplayHub> _hubContext;

    public DisplayNotificationService(IHubContext<Hubs.DisplayHub> hubContext)
        => _hubContext = hubContext;

    public async Task NotifyCreated(string sessionId, string title)
        => await _hubContext.Clients.All.SendAsync("OnSessionCreated", sessionId, title);

    public async Task NotifyUpdated(string sessionId)
        => await _hubContext.Clients.All.SendAsync("OnSessionUpdated", sessionId);

    public async Task NotifyDeleted(string sessionId)
        => await _hubContext.Clients.All.SendAsync("OnSessionDeleted", sessionId);
}
