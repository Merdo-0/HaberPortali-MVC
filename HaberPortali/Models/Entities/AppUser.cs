using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace HaberPortali.Models.Entities
{
    public class AppUser : IdentityUser
    {
        [Required(ErrorMessage = "Ad Soyad alanı zorunludur.")]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(300)]
        public string? Bio { get; set; }

        [StringLength(300)]
        public string? ProfileImageUrl { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        // İlişkiler
        public ICollection<News> NewsList { get; set; } = new List<News>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
        public ICollection<Bookmark> Bookmarks { get; set; } = new List<Bookmark>();
        public ICollection<ToDo> ToDos { get; set; } = new List<ToDo>();
    }
}