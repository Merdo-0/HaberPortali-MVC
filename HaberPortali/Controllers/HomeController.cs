using System.Diagnostics;
using System.Text.RegularExpressions;
using HaberPortali.Hubs;
using HaberPortali.Models;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HaberPortali.Controllers
{
    public class HomeController : Controller
    {
        private readonly NewsRepository _newsRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly CommentRepository _commentRepository;
        private readonly BookmarkRepository _bookmarkRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IHubContext<NewsHub> _hubContext;

        public HomeController(
            NewsRepository newsRepository,
            CategoryRepository categoryRepository,
            CommentRepository commentRepository,
            BookmarkRepository bookmarkRepository,
            UserManager<AppUser> userManager,
            IHubContext<NewsHub> hubContext)
        {
            _newsRepository = newsRepository;
            _categoryRepository = categoryRepository;
            _commentRepository = commentRepository;
            _bookmarkRepository = bookmarkRepository;
            _userManager = userManager;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetActiveOrderedAsync();
            var allPublished = await _newsRepository.GetPublishedAsync();
            var breaking = await _newsRepository.GetBreakingAsync(6);
            var featured = await _newsRepository.GetFeaturedAsync(5);
            var mostViewed = await _newsRepository.GetMostViewedAsync(5);

            if (featured.Count == 0)
                featured = allPublished.Take(5).ToList();

            var sections = categories
                .Select(c => new CategoryNewsSection
                {
                    Category = c,
                    NewsList = allPublished.Where(n => n.CategoryId == c.Id).Take(4).ToList()
                })
                .Where(s => s.NewsList.Count > 0)
                .Take(4)
                .ToList();

            var model = new HomeIndexViewModel
            {
                BreakingNews = breaking,
                FeaturedNews = featured,
                LatestNews = allPublished.Take(8).ToList(),
                MostViewedNews = mostViewed,
                Categories = categories,
                CategorySections = sections,
                TotalPublishedNews = allPublished.Count
            };

            return View(model);
        }

        public async Task<IActionResult> Category(int id, int page = 1)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

            const int pageSize = 9;
            if (page < 1) page = 1;

            var allItems = await _newsRepository.GetPublishedAsync(categoryId: id);
            var totalPages = Math.Max(1, (int)Math.Ceiling(allItems.Count / (double)pageSize));
            if (page > totalPages) page = totalPages;

            var model = new NewsListPageViewModel
            {
                PageTitle = category.Name,
                Description = category.Description,
                ActiveCategory = category,
                Categories = await _categoryRepository.GetActiveOrderedAsync(),
                NewsList = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                MostViewedNews = await _newsRepository.GetMostViewedAsync(5),
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = allItems.Count
            };

            return View("Category", model);
        }

        public async Task<IActionResult> Search(string? q, int page = 1)
        {
            const int pageSize = 9;
            if (page < 1) page = 1;

            var allItems = await _newsRepository.GetPublishedAsync(search: q);
            var totalPages = Math.Max(1, (int)Math.Ceiling(allItems.Count / (double)pageSize));
            if (page > totalPages) page = totalPages;

            var model = new NewsListPageViewModel
            {
                PageTitle = string.IsNullOrWhiteSpace(q) ? "Tüm Haberler" : $"Arama: \"{q.Trim()}\"",
                Description = string.IsNullOrWhiteSpace(q)
                    ? "Portalda yayýmlanan tüm güncel haberler."
                    : $"{allItems.Count} sonuç bulundu.",
                SearchQuery = q,
                Categories = await _categoryRepository.GetActiveOrderedAsync(),
                NewsList = allItems.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
                MostViewedNews = await _newsRepository.GetMostViewedAsync(5),
                CurrentPage = page,
                TotalPages = totalPages,
                TotalCount = allItems.Count
            };

            return View("Category", model);
        }

        public async Task<IActionResult> Detail(int id)
        {
            var news = await _newsRepository.GetByIdWithDetailsAsync(id);
            if (news == null)
                return NotFound();

            bool isStaff = User.IsInRole("Admin") || User.IsInRole("Editor");
            if (!news.IsPublished && !isStaff)
                return NotFound();

            if (news.IsPublished)
            {
                news.ViewCount++;
                _newsRepository.Update(news);
                await _newsRepository.SaveChangesAsync();
            }

            bool isBookmarked = false;
            var userId = _userManager.GetUserId(User);
            if (!string.IsNullOrEmpty(userId))
            {
                isBookmarked = await _bookmarkRepository.IsBookmarkedAsync(userId, news.Id);
            }

            var plainText = Regex.Replace(news.Content, "<.*?>", " ");
            var wordCount = plainText.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
            var readingMinutes = Math.Max(1, (int)Math.Ceiling(wordCount / 180.0));

            var model = new NewsDetailViewModel
            {
                News = news,
                ReadingMinutes = readingMinutes,
                IsBookmarked = isBookmarked,
                HasLiked = Request.Cookies.ContainsKey($"liked_news_{news.Id}"),
                ApprovedComments = await _commentRepository.GetApprovedByNewsIdAsync(news.Id),
                RelatedNews = await _newsRepository.GetRelatedAsync(news.Id, news.CategoryId, 4),
                MostViewedNews = await _newsRepository.GetMostViewedAsync(5),
                Categories = await _categoryRepository.GetActiveOrderedAsync()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(int newsId, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return Json(new { success = false, message = "Yorum alaný boþ býrakýlamaz." });

            var trimmed = content.Trim();
            if (trimmed.Length > 1000)
                return Json(new { success = false, message = "Yorum en fazla 1000 karakter olabilir." });

            var news = await _newsRepository.GetByIdAsync(newsId);
            if (news == null || !news.IsPublished)
                return Json(new { success = false, message = "Haber bulunamadý." });

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return Json(new { success = false, message = "Oturumunuz sona erdi." });

            var comment = new Comment
            {
                NewsId = newsId,
                UserId = user.Id,
                Content = trimmed,
                IsApproved = true,
                CreatedAt = DateTime.Now
            };

            await _commentRepository.AddAsync(comment);
            await _commentRepository.SaveChangesAsync();

            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                message = $"{user.FullName}, \"{news.Title}\" haberine yorum yaptý.",
                type = "comment",
                time = DateTime.Now.ToString("HH:mm")
            });

            return Json(new
            {
                success = true,
                commentId = comment.Id,
                authorName = user.FullName,
                content = comment.Content,
                createdAt = comment.CreatedAt.ToString("dd.MM.yyyy HH:mm")
            });
        }
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComment(int id, string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return Json(new { success = false, message = "Yorum alaný boþ býrakýlamaz." });

            var trimmed = content.Trim();
            if (trimmed.Length > 1000)
                return Json(new { success = false, message = "Yorum en fazla 1000 karakter olabilir." });

            var comment = await _commentRepository.GetByIdAsync(id);
            if (comment == null)
                return Json(new { success = false, message = "Yorum bulunamadý." });

            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId) || comment.UserId != currentUserId)
                return Json(new { success = false, message = "Bu yorumu düzenleme yetkiniz yok." });

            comment.Content = trimmed;
            _commentRepository.Update(comment);
            await _commentRepository.SaveChangesAsync();

            return Json(new
            {
                success = true,
                commentId = comment.Id,
                content = comment.Content
            });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _commentRepository.GetByIdAsync(id);
            if (comment == null)
                return Json(new { success = false, message = "Yorum bulunamadý." });

            var currentUserId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(currentUserId) || (comment.UserId != currentUserId && !User.IsInRole("Admin")))
                return Json(new { success = false, message = "Bu yorumu silme yetkiniz yok." });

            _commentRepository.Delete(comment);
            await _commentRepository.SaveChangesAsync();

            return Json(new { success = true, commentId = id });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LikeNews(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null || !news.IsPublished)
                return Json(new { success = false, message = "Haber bulunamadý." });

            var cookieKey = $"liked_news_{id}";
            bool liked;

            if (Request.Cookies.ContainsKey(cookieKey))
            {
                news.LikeCount = Math.Max(0, news.LikeCount - 1);
                Response.Cookies.Delete(cookieKey);
                liked = false;
            }
            else
            {
                news.LikeCount++;
                Response.Cookies.Append(cookieKey, "1", new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddDays(30),
                    HttpOnly = true
                });
                liked = true;
            }

            _newsRepository.Update(news);
            await _newsRepository.SaveChangesAsync();

            return Json(new { success = true, liked, likeCount = news.LikeCount });
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBookmark(int newsId)
        {
            var userId = _userManager.GetUserId(User);
            if (string.IsNullOrEmpty(userId))
                return Json(new { success = false, message = "Önce giriþ yapmalýsýnýz." });

            var existing = await _bookmarkRepository.GetByUserAndNewsAsync(userId, newsId);
            bool bookmarked;

            if (existing != null)
            {
                _bookmarkRepository.Delete(existing);
                bookmarked = false;
            }
            else
            {
                await _bookmarkRepository.AddAsync(new Bookmark
                {
                    NewsId = newsId,
                    UserId = userId,
                    CreatedAt = DateTime.Now
                });
                bookmarked = true;
            }

            await _bookmarkRepository.SaveChangesAsync();
            return Json(new { success = true, bookmarked });
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}