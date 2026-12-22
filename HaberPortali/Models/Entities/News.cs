using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class News
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Haber başlığı zorunludur.")]
        [StringLength(160)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Özet (spot) alanı zorunludur.")]
        [StringLength(400)]
        public string Summary { get; set; } = string.Empty;

        [Required(ErrorMessage = "Haber içeriği zorunludur.")]
        public string Content { get; set; } = string.Empty;

        [StringLength(300)]
        public string? ImageUrl { get; set; }

        public bool IsPublished { get; set; } = true;

        public bool IsFeatured { get; set; } = false;   // Manşet vitrininde göster

        public bool IsBreaking { get; set; } = false;   // Son Dakika bandında göster

        public int ViewCount { get; set; } = 0;

        public int LikeCount { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        // Kategori ilişkisi
        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        // Identity kullanıcı ilişkisi (Artık string GUID)
        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }

        // Yorum ve Kaydedilenler ilişkisi
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
    }
}