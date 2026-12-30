using Microsoft.AspNetCore.SignalR;
using System.Threading.Tasks;

namespace ProjectMVC.Hubs
{
    public class OrderHub : Hub
    {
        public async Task JoinUser(string userId)
        {
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
            }
        }

        public async Task JoinOrderTracking(int orderId)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"Order_{orderId}");
        }

        public async Task JoinAdmin()
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, "AdminChannel");
        }
    }
}
