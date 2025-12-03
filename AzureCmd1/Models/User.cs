using Microsoft.AspNetCore.Identity;

namespace AzureCmd1.Models
{
    public class User : IdentityUser
    {
        public List<Video> Videos { get; set; } = new List<Video>();
    }
}
