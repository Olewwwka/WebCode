using IdentityService.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure
{
    public class IdentityServiceDbContext : DbContext
    {
        public DbSet<UserEntity> Users { get; set; }
        public DbSet<RoleEntity> Roles { get; set; }
        public DbSet<UserFriend> Friends { get; set; }
        public IdentityServiceDbContext(DbContextOptions<IdentityServiceDbContext> options) : base(options)
        {
            
        }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityServiceDbContext).Assembly);
        }
    }
}
