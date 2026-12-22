using HaberPortali.Models.Entities;

namespace HaberPortali.Models.ViewModels
{
    public class HomeIndexViewModel
    {
        public List<News> BreakingNews { get; set; } = new();
        public List<News> FeaturedNews { get; set; } = new();
        public List<News> LatestNews { get; set; } = new();
        public List<News> MostViewedNews { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
        public List<CategoryNewsSection> CategorySections { get; set; } = new();
        public int TotalPublishedNews { get; set; }
    }

    public class CategoryNewsSection
    {
        public Category Category { get; set; } = null!;
        public List<News> NewsList { get; set; } = new();
    }

    public class NewsListPageViewModel
    {
        public string PageTitle { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? SearchQuery { get; set; }
        public Category? ActiveCategory { get; set; }
        public List<Category> Categories { get; set; } = new();
        public List<News> NewsList { get; set; } = new();
        public List<News> MostViewedNews { get; set; } = new();
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; }
    }

    public class NewsDetailViewModel
    {
        public News News { get; set; } = null!;
        public int ReadingMinutes { get; set; } = 1;
        public bool IsBookmarked { get; set; }
        public bool HasLiked { get; set; }
        public List<Comment> ApprovedComments { get; set; } = new();
        public List<News> RelatedNews { get; set; } = new();
        public List<News> MostViewedNews { get; set; } = new();
        public List<Category> Categories { get; set; } = new();
    }
}