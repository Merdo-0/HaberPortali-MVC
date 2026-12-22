using AutoMapper;
using HaberPortali.Hubs;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;

namespace HaberPortali.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class NewsController : Controller
    {
        private readonly NewsRepository _newsRepository;
        private readonly CategoryRepository _categoryRepository;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NewsHub> _hubContext;

        public NewsController(
            NewsRepository newsRepository,
            CategoryRepository categoryRepository,
            IMapper mapper,
            UserManager<AppUser> userManager,
            IWebHostEnvironment env,
            IHubContext<NewsHub> hubContext)
        {
            _newsRepository = newsRepository;
            _categoryRepository = categoryRepository;
            _mapper = mapper;
            _userManager = userManager;
            _env = env;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index(int? categoryId, string? status, string? search)
        {
            var list = await _newsRepository.GetAllWithDetailsAsync();

            if (categoryId.HasValue)
                list = list.Where(n => n.CategoryId == categoryId.Value).ToList();

            if (!string.IsNullOrWhiteSpace(status))
            {
                list = status switch
                {
                    "published" => list.Where(n => n.IsPublished).ToList(),
                    "draft" => list.Where(n => !n.IsPublished).ToList(),
                    "featured" => list.Where(n => n.IsFeatured).ToList(),
                    "breaking" => list.Where(n => n.IsBreaking).ToList(),
                    _ => list
                };
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                list = list.Where(n =>
                    n.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    n.Summary.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            ViewBag.Categories = await _categoryRepository.GetAllWithNewsCountAsync();
            ViewBag.SelectedCategory = categoryId;
            ViewBag.SelectedStatus = status;
            ViewBag.Search = search;

            var model = _mapper.Map<List<NewsViewModel>>(list);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new NewsViewModel
            {
                IsPublished = true,
                Categories = await GetCategorySelectListAsync()
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(NewsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategorySelectListAsync(model.CategoryId);
                return View(model);
            }

            var news = _mapper.Map<News>(model);
            news.UserId = _userManager.GetUserId(User)!;
            news.CreatedAt = DateTime.Now;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var (url, error) = await SaveImageAsync(model.ImageFile);
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), error);
                    model.Categories = await GetCategorySelectListAsync(model.CategoryId);
                    return View(model);
                }
                news.ImageUrl = url;
            }
            else
            {
                news.ImageUrl = "/images/news/haber-1.svg";
            }

            await _newsRepository.AddAsync(news);
            await _newsRepository.SaveChangesAsync();

            // Admin paneline anlık SignalR bildirimi
            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                message = $"Yeni haber eklendi: {news.Title}",
                type = "news",
                time = DateTime.Now.ToString("HH:mm")
            });

            // Hem yayında hem son dakika işaretlendiyse ziyaretçilere anlık bant gönder
            if (news.IsPublished && news.IsBreaking)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveBreakingNews", new
                {
                    title = news.Title,
                    newsId = news.Id,
                    sentAt = DateTime.Now.ToString("HH:mm")
                });
            }

            TempData["Success"] = "Haber başarıyla kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null)
                return NotFound();

            var model = _mapper.Map<NewsViewModel>(news);
            model.Categories = await GetCategorySelectListAsync(news.CategoryId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, NewsViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                model.Categories = await GetCategorySelectListAsync(model.CategoryId);
                return View(model);
            }

            var existing = await _newsRepository.GetByIdAsync(id);
            if (existing == null)
                return NotFound();

            _mapper.Map(model, existing);
            existing.UpdatedAt = DateTime.Now;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var (url, error) = await SaveImageAsync(model.ImageFile);
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.ImageFile), error);
                    model.ImageUrl = existing.ImageUrl;
                    model.Categories = await GetCategorySelectListAsync(model.CategoryId);
                    return View(model);
                }

                DeleteOldImage(existing.ImageUrl);
                existing.ImageUrl = url;
            }

            _newsRepository.Update(existing);
            await _newsRepository.SaveChangesAsync();

            TempData["Success"] = "Haber başarıyla güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null)
                return NotFound();

            DeleteOldImage(news.ImageUrl);
            _newsRepository.Delete(news);
            await _newsRepository.SaveChangesAsync();

            TempData["Success"] = "Haber silindi.";
            return RedirectToAction(nameof(Index));
        }

        // AJAX: Yayın durumu değiştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePublish(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            news.IsPublished = !news.IsPublished;
            news.UpdatedAt = DateTime.Now;
            _newsRepository.Update(news);
            await _newsRepository.SaveChangesAsync();

            return Json(new { success = true, isPublished = news.IsPublished });
        }

        // AJAX: Manşet durumu değiştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFeatured(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            news.IsFeatured = !news.IsFeatured;
            news.UpdatedAt = DateTime.Now;
            _newsRepository.Update(news);
            await _newsRepository.SaveChangesAsync();

            return Json(new { success = true, isFeatured = news.IsFeatured });
        }

        // AJAX: Son dakika durumu değiştir (+ canlı SignalR yayını)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleBreaking(int id)
        {
            var news = await _newsRepository.GetByIdAsync(id);
            if (news == null)
                return Json(new { success = false, message = "Haber bulunamadı." });

            news.IsBreaking = !news.IsBreaking;
            news.UpdatedAt = DateTime.Now;
            _newsRepository.Update(news);
            await _newsRepository.SaveChangesAsync();

            if (news.IsBreaking && news.IsPublished)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveBreakingNews", new
                {
                    title = news.Title,
                    newsId = news.Id,
                    sentAt = DateTime.Now.ToString("HH:mm")
                });
            }

            return Json(new { success = true, isBreaking = news.IsBreaking });
        }

        private async Task<List<SelectListItem>> GetCategorySelectListAsync(int? selectedId = null)
        {
            var categories = await _categoryRepository.GetActiveOrderedAsync();
            return categories.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = selectedId.HasValue && c.Id == selectedId.Value
            }).ToList();
        }

        private async Task<(string? Url, string? Error)> SaveImageAsync(IFormFile file)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(extension))
                return (null, "Sadece JPG, PNG veya WEBP formatında görsel yükleyebilirsiniz.");

            if (file.Length > 5 * 1024 * 1024)
                return (null, "Görsel boyutu en fazla 5 MB olabilir.");

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var uploadFolder = Path.Combine(webRoot, "uploads", "news");
            Directory.CreateDirectory(uploadFolder);

            var uniqueFileName = $"{Guid.NewGuid()}{extension}";
            var filePath = Path.Combine(uploadFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return ($"/uploads/news/{uniqueFileName}", null);
        }

        private void DeleteOldImage(string? imageUrl)
        {
            // Sadece kullanıcının yüklediği dosyaları sil; Seed SVG kapaklara dokunma
            if (string.IsNullOrWhiteSpace(imageUrl) || !imageUrl.StartsWith("/uploads/news/", StringComparison.OrdinalIgnoreCase))
                return;

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var fullPath = Path.Combine(webRoot, imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}