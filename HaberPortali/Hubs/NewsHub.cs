using System.Collections.Concurrent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HaberPortali.Hubs
{
    public class NewsHub : Hub
    {
        private static readonly ConcurrentDictionary<string, byte> OnlineConnections = new();

        public override async Task OnConnectedAsync()
        {
            OnlineConnections.TryAdd(Context.ConnectionId, 0);
            await Clients.All.SendAsync("ReceiveOnlineCount", OnlineConnections.Count);
            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            OnlineConnections.TryRemove(Context.ConnectionId, out _);
            await Clients.All.SendAsync("ReceiveOnlineCount", OnlineConnections.Count);
            await base.OnDisconnectedAsync(exception);
        }

        // Sadece Admin ve Editor rolleri bildirim grubuna katılabilsin
        public async Task JoinAdminGroup()
        {
            if (Context.User?.IsInRole("Admin") == true || Context.User?.IsInRole("Editor") == true)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, "Admins");
            }
        }

        // Admin panelinden ön yüze anlık Son Dakika bandı gönderme
        [Authorize(Roles = "Admin,Editor")]
        public async Task SendBreakingNews(string title, int? newsId = null)
        {
            if (string.IsNullOrWhiteSpace(title))
                return;

            await Clients.All.SendAsync("ReceiveBreakingNews", new
            {
                title = title.Trim(),
                newsId,
                sentAt = DateTime.Now.ToString("HH:mm")
            });
        }
    }
}