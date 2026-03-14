namespace IdentityService.Core.Abstractions.Services
{
    public interface ISeeder
    {
        Task InitializeRolesAsync(IServiceProvider serviceProvider);
    }
}
