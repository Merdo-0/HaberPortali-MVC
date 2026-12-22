using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class Category
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        public string? Slug { get; set; }

        [StringLength(250)]
        public string? Description { get; set; }

        [StringLength(30)]
        public string ColorClass { get; set; } = "bg-primary";

        public int DisplayOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;

        // İlişki
        public ICollection<News> NewsList { get; set; } = new List<News>();
    }
}