using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CST8359_Assignment1.Hubs
{
    // Only logged-in users can connect. This also guarantees Context.UserIdentifier
    // is set, which Clients.User(...) needs for the private notification.
    [Authorize]
    public class EventHub : Hub
    {
        public static string GroupName(int eventId) => $"event-{eventId}";

        public Task JoinEventGroup(int eventId) =>
            Groups.AddToGroupAsync(Context.ConnectionId, GroupName(eventId));

        public Task LeaveEventGroup(int eventId) =>
            Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(eventId));
    }
}