using System.ComponentModel.DataAnnotations;

namespace HaberPortali.Models.Entities
{
    public class Bookmark
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public int NewsId { get; set; }
        public News? News { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;
        public AppUser? User { get; set; }
    }
}