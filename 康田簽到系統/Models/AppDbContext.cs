using Microsoft.EntityFrameworkCore;

namespace ±d¥ÐÃ±¨ì¨t²Î.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Student> Students { get; set; } = null!;
        public DbSet<Attendance> Attendances { get; set; } = null!;
    }
}
