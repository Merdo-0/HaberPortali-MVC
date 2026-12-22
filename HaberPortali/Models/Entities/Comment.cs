using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class Comment
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Yorum boş bırakılamaz.")]
        [StringLength(1000, ErrorMessage = "Yorum en fazla 1000 karakter olabilir.")]
        public string Content { get; set; } = string.Empty;

        // Varsayılan true: yorum anında görünür; admin panelinden gizlenebilir veya silinebilir
        public bool IsApproved { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int NewsId { get; set; }
        public News? News { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }
    }
}