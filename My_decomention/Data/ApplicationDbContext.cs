using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using My_decomention.Models;

namespace My_decomention.Data
{
    public class ApplicationDbContext : IdentityDbContext<User_App>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Models.User_App> Users { get; set; } = default;
        public DbSet<Models.Document> Documents { get; set; } = default;
    }
}
