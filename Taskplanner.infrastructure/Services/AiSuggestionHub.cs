using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace Taskplanner.Infrastructure.Services
{
    public class AiSuggestionHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            var uid = Context.User?.FindFirst("uid")?.Value
                ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            Console.WriteLine($"Connected: {uid}");

            if (!string.IsNullOrEmpty(uid))
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, uid);
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var uid = Context.User?.FindFirst("uid")?.Value
                ?? Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!string.IsNullOrEmpty(uid))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, uid);
            }

            await base.OnDisconnectedAsync(exception);
        }
    }


    public class CustomUserIdProvider : IUserIdProvider
    {
        public string? GetUserId(HubConnectionContext connection)
        {
            return connection.User?.FindFirst("uid")?.Value
                ?? connection.User?.Identity?.Name;
        }
    }
}
