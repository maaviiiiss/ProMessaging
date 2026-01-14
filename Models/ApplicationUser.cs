using Microsoft.AspNetCore.Identity;

namespace ProMessaging.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
    }
}