using System.ComponentModel.DataAnnotations;
using HaberPortali.Models.Entities;

namespace HaberPortali.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalNews { get; set; }
        public int PublishedNews { get; set; }
        public int DraftNews { get; set; }
        public int FeaturedNews { get; set; }
        public int TotalViews { get; set; }
        public int TotalCategories { get; set; }
        public int TotalUsers { get; set; }
        public int TotalComments { get; set; }
        public int PendingComments { get; set; }
        public int PendingToDos { get; set; }

        public List<string> CategoryChartLabels { get; set; } = new();
        public List<int> CategoryChartData { get; set; } = new();

        public List<string> TopNewsLabels { get; set; } = new();
        public List<int> TopNewsViews { get; set; } = new();

        public List<News> RecentNews { get; set; } = new();
        public List<ToDo> UpcomingToDos { get; set; } = new();
        public List<Comment> RecentComments { get; set; } = new();
    }

    public class RoleViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Rol adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Rol adı en fazla 50 karakter olabilir.")]
        [Display(Name = "Rol Adı")]
        public string Name { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Açıklama")]
        public string? Description { get; set; }

        public int UserCount { get; set; }
        public bool IsCoreRole { get; set; }
    }

    public class UserWithRolesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public List<string> Roles { get; set; } = new();
        public int NewsCount { get; set; }
    }

    public class AssignRolesViewModel
    {
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public List<RoleCheckboxItem> Roles { get; set; } = new();
    }

    public class RoleCheckboxItem
    {
        public string RoleName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsSelected { get; set; }
    }
}