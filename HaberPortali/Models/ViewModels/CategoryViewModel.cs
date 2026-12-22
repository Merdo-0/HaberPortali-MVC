using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.ViewModels
{
    public class CategoryViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Kategori adı zorunludur.")]
        [StringLength(80, ErrorMessage = "Kategori adı en fazla 80 karakter olabilir.")]
        [Display(Name = "Kategori Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "URL Kısa Adı (Slug)")]
        public string? Slug { get; set; }

        [StringLength(250)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Display(Name = "Etiket Rengi")]
        public string ColorClass { get; set; } = "bg-primary";

        [Display(Name = "Sıra")]
        public int DisplayOrder { get; set; } = 0;

        [Display(Name = "Aktif")]
        public bool IsActive { get; set; } = true;

        public int NewsCount { get; set; }
    }
}