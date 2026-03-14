namespace IdentityService.Application.Contracts.Requests
{
    public record FriendRequest(Guid UserId, Guid FriendId)
    {
    }
}
