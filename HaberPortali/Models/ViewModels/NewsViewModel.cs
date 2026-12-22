using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HaberPortali.Models.ViewModels
{
    public class NewsViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Haber başlığı zorunludur.")]
        [StringLength(160, ErrorMessage = "Başlık en fazla 160 karakter olabilir.")]
        [Display(Name = "Başlık")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Özet (spot) alanı zorunludur.")]
        [StringLength(400, ErrorMessage = "Özet en fazla 400 karakter olabilir.")]
        [Display(Name = "Özet")]
        public string Summary { get; set; } = string.Empty;

        [Required(ErrorMessage = "Haber içeriği zorunludur.")]
        [Display(Name = "İçerik")]
        public string Content { get; set; } = string.Empty;

        public string? ImageUrl { get; set; }

        [Display(Name = "Kapak Görseli")]
        public IFormFile? ImageFile { get; set; }

        [Display(Name = "Yayında")]
        public bool IsPublished { get; set; } = true;

        [Display(Name = "Manşette Göster")]
        public bool IsFeatured { get; set; } = false;

        [Display(Name = "Son Dakika")]
        public bool IsBreaking { get; set; } = false;

        [Required(ErrorMessage = "Lütfen bir kategori seçiniz.")]
        [Range(1, int.MaxValue, ErrorMessage = "Lütfen geçerli bir kategori seçiniz.")]
        [Display(Name = "Kategori")]
        public int CategoryId { get; set; }

        public string? CategoryName { get; set; }
        public string? AuthorName { get; set; }
        public int ViewCount { get; set; }
        public int LikeCount { get; set; }
        public DateTime CreatedAt { get; set; }

        public List<SelectListItem>? Categories { get; set; }
    }
}