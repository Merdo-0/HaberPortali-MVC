using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Description { get; set; }

        public bool IsActive { get; set; } = true;

        // İlişki: Bir kategorinin altında birden fazla haber olabilir (1'e Çok)
        public ICollection<News>? NewsList { get; set; }
    }
}