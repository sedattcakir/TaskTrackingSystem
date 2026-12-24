using Microsoft.EntityFrameworkCore;
using TaskTrackingSystem.Models;

namespace TaskTrackingSystem.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<TaskItem> Tasks { get; set; }
        public DbSet<User> Users{ get; set; }
        public DbSet<TaskAssignment> TaskAssignments { get; set; }
        public DbSet<Project> Projects { get; set; }
        public DbSet<StatusType> StatusTypes { get; set; }
        public DbSet<PriorityTypes> PriorityTypes { get; set; }
        public DbSet<AuditLog> AuditLogs { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Sabit kayıtlar: durum ve öncelik listeleri kurulumla birlikte gelir.
            modelBuilder.Entity<StatusType>().HasData(
                new StatusType { Id = Guid.Parse("10000000-0000-0000-0000-000000000001"), Code = 0, Name = "Bekliyor" },
                new StatusType { Id = Guid.Parse("10000000-0000-0000-0000-000000000002"), Code = 1, Name = "Yapılıyor" },
                new StatusType { Id = Guid.Parse("10000000-0000-0000-0000-000000000003"), Code = 2, Name = "Tamamlandı" });

            modelBuilder.Entity<PriorityTypes>().HasData(
                new PriorityTypes { Id = Guid.Parse("20000000-0000-0000-0000-000000000001"), Code = 0, Name = "Düşük" },
                new PriorityTypes { Id = Guid.Parse("20000000-0000-0000-0000-000000000002"), Code = 1, Name = "Orta" },
                new PriorityTypes { Id = Guid.Parse("20000000-0000-0000-0000-000000000003"), Code = 2, Name = "Yüksek" });
        }
    }
}
