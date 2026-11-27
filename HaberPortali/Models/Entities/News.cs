using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HaberPortali.Models.Entities
{
    public class News
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Haber başlığı zorunludur.")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Kısa özet zorunludur.")]
        [StringLength(500)]
        public string Summary { get; set; } = string.Empty;

        [Required(ErrorMessage = "Haber içeriği zorunludur.")]
        public string Content { get; set; } = string.Empty;

        [StringLength(250)]
        public string? ImageUrl { get; set; }

        public DateTime CreatedDate { get; set; } = DateTime.Now;

        public bool IsPublished { get; set; } = true;

        // Kategori İlişkisi (Yabancı Anahtar / Foreign Key)
        [Required]
        public int CategoryId { get; set; }

        [ForeignKey("CategoryId")]
        public Category? Category { get; set; }

        // Haberi Ekleyen Yönetici İlişkisi (Yabancı Anahtar / Foreign Key)
        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }
    }
}