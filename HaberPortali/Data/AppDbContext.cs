using HaberPortali.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Data
{
    public class AppDbContext : IdentityDbContext<AppUser, AppRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<News> News { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<Bookmark> Bookmarks { get; set; }
        public DbSet<ToDo> ToDos { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Identity tabloları için zorunlu

            // News -> Category (Kategori silinirken bağlı haberler varsa engelle)
            builder.Entity<News>()
                .HasOne(n => n.Category)
                .WithMany(c => c.NewsList)
                .HasForeignKey(n => n.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // News -> AppUser (Çift cascade yolunu önlemek için Restrict)
            builder.Entity<News>()
                .HasOne(n => n.User)
                .WithMany(u => u.NewsList)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Comment -> News (Haber silinince yorumları da silinsin)
            builder.Entity<Comment>()
                .HasOne(c => c.News)
                .WithMany(n => n.Comments)
                .HasForeignKey(c => c.NewsId)
                .OnDelete(DeleteBehavior.Cascade);

            // Comment -> AppUser (Çift cascade yolunu önlemek için Restrict)
            builder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Bookmark -> News (Haber silinince kayıtları da silinsin)
            builder.Entity<Bookmark>()
                .HasOne(b => b.News)
                .WithMany(n => n.Bookmarks)
                .HasForeignKey(b => b.NewsId)
                .OnDelete(DeleteBehavior.Cascade);

            // Bookmark -> AppUser (Çift cascade yolunu önlemek için Restrict)
            builder.Entity<Bookmark>()
                .HasOne(b => b.User)
                .WithMany(u => u.Bookmarks)
                .HasForeignKey(b => b.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Aynı kullanıcı aynı haberi bir kez kaydedebilsin
            builder.Entity<Bookmark>()
                .HasIndex(b => new { b.NewsId, b.UserId })
                .IsUnique();

            // ToDo -> AppUser (İsteğe bağlı ilişki; kullanıcı silinirse görev boşta kalsın)
            builder.Entity<ToDo>()
                .HasOne(t => t.User)
                .WithMany(u => u.ToDos)
                .HasForeignKey(t => t.UserId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);
        }
    }
}