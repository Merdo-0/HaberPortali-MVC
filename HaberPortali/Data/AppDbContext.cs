using HaberPortali.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<News> News { get; set; }

        // Veritabanı ilk oluşturulduğunda içine hazır Admin ve Kategoriler ekler (Seed Data)
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    FullName = "Sistem Yöneticisi",
                    Username = "admin",
                    Password = "123",
                    Role = "Admin"
                }
            );

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Gündem", Description = "Türkiye ve dünyadan son dakika gelişmeleri", IsActive = true },
                new Category { Id = 2, Name = "Teknoloji", Description = "Yazılım, donanım ve bilim haberleri", IsActive = true },
                new Category { Id = 3, Name = "Spor", Description = "Futbol, basketbol ve spor dünyası", IsActive = true }
            );
        }
    }
}