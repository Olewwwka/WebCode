using IdentityService.Core.Abstractions.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace IdentityService.API.SignalR
{
    public class PresenceHub : Hub
    {
        private readonly IUsersRepository _usersRepository;
        public PresenceHub(IUsersRepository usersRepository)
        {
            _usersRepository = usersRepository;
        }

        public override async Task OnConnectedAsync()
        {
            var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdClaim, out var userId))
            {
                await _usersRepository.SetOnlineStatus(userId, true); 
                await Clients.Others.SendAsync("UserOnline", userId);  
            }

            await base.OnConnectedAsync();
        }

        public override async Task OnDisconnectedAsync(Exception? exception)
        {
            var userIdClaim = Context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdClaim, out var userId))
            {
                await _usersRepository.SetOnlineStatus(userId, false); 
                await Clients.Others.SendAsync("UserOffline", userId); 
            }

            await base.OnDisconnectedAsync(exception);
        }
    }
}
