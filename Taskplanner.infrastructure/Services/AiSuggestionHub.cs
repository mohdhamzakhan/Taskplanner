using Microsoft.AspNetCore.SignalR;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Taskplanner.Infrastructure.Services
{
    public class AiSuggestionHub : Hub
    {
        public override async Task OnConnectedAsync()
        {
            Console.WriteLine(Context.UserIdentifier);
            await base.OnConnectedAsync();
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
