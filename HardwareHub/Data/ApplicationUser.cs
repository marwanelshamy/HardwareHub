using Microsoft.AspNetCore.Identity;

namespace HardwareHub.Models      // must be exactly this
{
    public class ApplicationUser : IdentityUser    // must say public
    {
        public string FullName { get; set; } = string.Empty;
    }
}
