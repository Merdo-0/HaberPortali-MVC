using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HaberPortali.Models.ViewModels
{
    public class ToDoViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Görev başlığı zorunludur.")]
        [StringLength(150, ErrorMessage = "Başlık en fazla 150 karakter olabilir.")]
        [Display(Name = "Görev Başlığı")]
        public string Title { get; set; } = string.Empty;

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        [Display(Name = "Tamamlandı")]
        public bool IsCompleted { get; set; }

        [Display(Name = "Öncelik")]
        public string Priority { get; set; } = "Orta";

        [DataType(DataType.Date)]
        [Display(Name = "Son Tarih")]
        public DateTime? DueDate { get; set; }

        public DateTime CreatedAt { get; set; }

        [Display(Name = "Atanan Kişi")]
        public string? UserId { get; set; }

        public string? AssignedUserName { get; set; }

        public List<SelectListItem>? Users { get; set; }
    }
}