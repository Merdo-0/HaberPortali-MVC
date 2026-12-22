using HaberPortali.Hubs;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class AdminController : Controller
    {
        private readonly NewsRepository _newsRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly CommentRepository _commentRepository;
        private readonly ToDoRepository _toDoRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<NewsHub> _hubContext;

        public AdminController(
            NewsRepository newsRepository,
            CategoryRepository categoryRepository,
            CommentRepository commentRepository,
            ToDoRepository toDoRepository,
            UserManager<AppUser> userManager,
            IHubContext<NewsHub> hubContext)
        {
            _newsRepository = newsRepository;
            _categoryRepository = categoryRepository;
            _commentRepository = commentRepository;
            _toDoRepository = toDoRepository;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index()
        {
            var allNews = await _newsRepository.GetAllWithDetailsAsync();
            var allCategories = await _categoryRepository.GetAllWithNewsCountAsync();
            var allComments = await _commentRepository.GetAllWithDetailsAsync();
            var allToDos = await _toDoRepository.GetAllWithUserAsync();
            var totalUsers = await _userManager.Users.CountAsync();

            var topNews = allNews
                .OrderByDescending(n => n.ViewCount)
                .Take(5)
                .ToList();

            var model = new AdminDashboardViewModel
            {
                TotalNews = allNews.Count,
                PublishedNews = allNews.Count(n => n.IsPublished),
                DraftNews = allNews.Count(n => !n.IsPublished),
                FeaturedNews = allNews.Count(n => n.IsFeatured),
                TotalViews = allNews.Sum(n => n.ViewCount),
                TotalCategories = allCategories.Count,
                TotalUsers = totalUsers,
                TotalComments = allComments.Count,
                PendingComments = allComments.Count(c => !c.IsApproved),
                PendingToDos = allToDos.Count(t => !t.IsCompleted),

                CategoryChartLabels = allCategories.Select(c => c.Name).ToList(),
                CategoryChartData = allCategories.Select(c => c.NewsList.Count).ToList(),

                TopNewsLabels = topNews
                    .Select(n => n.Title.Length > 26 ? n.Title[..23] + "..." : n.Title)
                    .ToList(),
                TopNewsViews = topNews.Select(n => n.ViewCount).ToList(),

                RecentNews = allNews.Take(5).ToList(),
                UpcomingToDos = allToDos.Where(t => !t.IsCompleted).Take(5).ToList(),
                RecentComments = allComments.Take(5).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BroadcastBreakingNews(string message, int? newsId = null)
        {
            if (string.IsNullOrWhiteSpace(message))
                return Json(new { success = false, message = "Lütfen duyuru metnini giriniz." });

            var cleanTitle = message.Trim();

            await _hubContext.Clients.All.SendAsync("ReceiveBreakingNews", new
            {
                title = cleanTitle,
                newsId,
                sentAt = DateTime.Now.ToString("HH:mm")
            });

            return Json(new { success = true, message = "Son dakika yayını tüm ziyaretçilere gönderildi." });
        }
    }
}