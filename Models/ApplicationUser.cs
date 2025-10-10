using Microsoft.AspNetCore.Identity;

namespace Backend.Models
{
    public class ApplicationUser: IdentityUser
    {
        public string FullName { get; set; }
        public bool IsBlocked { get; set; } = false;
        public DateTime CreatedAt { get; set; } =DateTime.UtcNow;
    }
}
