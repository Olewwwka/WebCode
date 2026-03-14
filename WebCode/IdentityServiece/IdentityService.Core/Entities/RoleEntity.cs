namespace IdentityService.Core.Entities
{
    public class RoleEntity
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string Description {  get; set; }

        public RoleEntity()
        {
            
        }
    }
}
