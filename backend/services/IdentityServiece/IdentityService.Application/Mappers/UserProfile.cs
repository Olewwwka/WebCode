using AutoMapper;
using IdentityService.Application.DTO;
using IdentityService.Application.UseCases.Commands;
using IdentityService.Core.Entities;

namespace IdentityService.Application.Mappers
{
    public class UserProfile : Profile
    {
        public UserProfile()
        {
            CreateMap<UserEntity, UserDto>()
                .ForMember(dest => dest.Role, opt => opt.MapFrom(src => src.Role != null ? src.Role.Name : string.Empty));

            CreateMap<RegisterUserCommand, UserEntity>()
             .ForMember(dest => dest.Id, opt => opt.MapFrom(src => Guid.NewGuid()))
             .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
             .ForMember(dest => dest.RoleId, opt => opt.Ignore())
             .ForMember(dest => dest.Role, opt => opt.Ignore())
             .ForMember(dest => dest.Friends, opt => opt.Ignore())
             .ForMember(dest => dest.FriendOf, opt => opt.Ignore())
             .ForMember(dest => dest.PhotoPath, opt => opt.Ignore())
             .ForMember(dest => dest.IsOnline, opt => opt.Ignore())
             .ForMember(dest => dest.LastOnline, opt => opt.Ignore());

            CreateMap<UserFriend, UsersSideBarBarModel>()
                .ForMember(dest => dest.Id, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    var currentUserId = (Guid)context.Items["CurrentUserId"];
                    return src.UserId == currentUserId ? src.FriendId : src.UserId;
                }))
                .ForMember(dest => dest.Name, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    var currentUserId = (Guid)context.Items["CurrentUserId"];
                    return src.UserId == currentUserId ? src.Friend.Name : src.User.Name;
                }))
                .ForMember(dest => dest.PhotoPath, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    var currentUserId = (Guid)context.Items["CurrentUserId"];
                    return src.UserId == currentUserId ? src.Friend.PhotoPath : src.User.PhotoPath;
                }))
                .ForMember(dest => dest.IsOnline, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    var currentUserId = (Guid)context.Items["CurrentUserId"];
                    return src.UserId == currentUserId ? src.Friend.IsOnline : src.User.IsOnline;
                }))
                .ForMember(dest => dest.LastOnline, opt => opt.MapFrom((src, dest, _, context) =>
                {
                    var currentUserId = (Guid)context.Items["CurrentUserId"];
                    return src.UserId == currentUserId ? src.Friend.LastOnline : src.User.LastOnline;
                }))
                .ForMember(dest => dest.FriendStatus, opt => opt.MapFrom(src => src.FriendStatus));

        }

    }
}
