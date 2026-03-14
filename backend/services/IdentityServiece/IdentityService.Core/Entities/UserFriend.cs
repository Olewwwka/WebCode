using IdentityService.Core.Enums;

namespace IdentityService.Core.Entities
{
    public class UserFriend
    {
        public Guid Id { get; set; }
        public Guid UserId { get; set; }
        public UserEntity User{ get; set; }

        public Guid FriendId { get; set; }
        public UserEntity Friend { get; set; }

        public FriendStatus FriendStatus { get; set; }

        public UserFriend()
        {
            
        }

    }
}
