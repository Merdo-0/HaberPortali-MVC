using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace HaberPortali.Models.Entities
{
    public class AppRole : IdentityRole
    {
        [StringLength(200)]
        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}