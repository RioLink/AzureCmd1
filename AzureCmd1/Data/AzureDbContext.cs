using AzureCmd1.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Practicas_Azure.Data
{
    public class AzureDbContext : IdentityDbContext<User>
    {
        public AzureDbContext(DbContextOptions<AzureDbContext> options) : base(options)
        {

        }

        public DbSet<Video> Videos { get; set; }
    }
}
