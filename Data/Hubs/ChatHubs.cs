using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ProMessaging.Hubs
{
    [Authorize]
    public class ChatHub : Hub
    {
        public Task JoinConversation(string conversationId)
            => Groups.AddToGroupAsync(Context.ConnectionId, $"conv-{conversationId}");

        public Task LeaveConversation(string conversationId)
            => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conv-{conversationId}");
    }
}