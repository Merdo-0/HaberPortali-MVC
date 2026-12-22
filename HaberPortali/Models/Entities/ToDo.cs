using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class ToDo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Görev başlığı zorunludur.")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        public bool IsCompleted { get; set; } = false;

        [StringLength(20)]
        public string Priority { get; set; } = "Orta"; // Düşük, Orta, Yüksek

        public DateTime? DueDate { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // İsteğe bağlı atanan kullanıcı
        public string? UserId { get; set; }
        public AppUser? User { get; set; }
    }
}