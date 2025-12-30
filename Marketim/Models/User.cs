namespace Marketim.Models
{
    public class User
    {
        public long Id { get; set; }
        public string Username { get; set; } = "";
        public string FullName { get; set; } = "";
        public long RoleId { get; set; }
        public string RoleName { get; set; } = "";
        public bool IsActive { get; set; }
    }
}
