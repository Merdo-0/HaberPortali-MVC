using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace HaberPortali.Controllers
{
    [Authorize]
    public class NewsController : Controller
    {
        private readonly IRepository<News> _newsRepository;
        private readonly IRepository<Category> _categoryRepository;
        private readonly IWebHostEnvironment _env;

        public NewsController(
            IRepository<News> newsRepository,
            IRepository<Category> categoryRepository,
            IWebHostEnvironment env)
        {
            _newsRepository = newsRepository;
            _categoryRepository = categoryRepository;
            _env = env;
        }

        // 1. Haberleri Kategori ve Editör bilgisiyle birlikte listele
        public IActionResult Index()
        {
            var newsList = _newsRepository.GetAll(n => n.Category, n => n.User)
                                          .OrderByDescending(n => n.CreatedDate)
                                          .ToList();
            return View(newsList);
        }

        // 2. Yeni Haber Ekleme Sayfası (Formu Gösterir)
        [HttpGet]
        public IActionResult Create()
        {
            var viewModel = new NewsViewModel
            {
                Categories = GetCategorySelectList()
            };
            return View(viewModel);
        }

        // 3. Yeni Haber Kaydetme İşlemi
        [HttpPost]
        public async Task<IActionResult> Create(NewsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = GetCategorySelectList();
                return View(model);
            }

            // Giriş yapmış yöneticinin ID'sini Cookie (Claim) içinden oku
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            int currentUserId = int.TryParse(userIdClaim, out int parsedId) ? parsedId : 1;

            // Resim yüklendiyse sunucuya kaydet
            string? savedImagePath = await SaveImageAsync(model.ImageFile);

            var news = new News
            {
                Title = model.Title,
                Summary = model.Summary,
                Content = model.Content,
                CategoryId = model.CategoryId,
                IsPublished = model.IsPublished,
                ImageUrl = savedImagePath,
                CreatedDate = DateTime.Now,
                UserId = currentUserId
            };

            _newsRepository.Add(news);
            _newsRepository.Save();

            TempData["Success"] = "Haber başarıyla eklendi.";
            return RedirectToAction("Index");
        }

        // 4. Haber Düzenleme Sayfası
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var news = _newsRepository.GetById(id);
            if (news == null) return NotFound();

            var viewModel = new NewsViewModel
            {
                Id = news.Id,
                Title = news.Title,
                Summary = news.Summary,
                Content = news.Content,
                CategoryId = news.CategoryId,
                IsPublished = news.IsPublished,
                ExistingImageUrl = news.ImageUrl,
                Categories = GetCategorySelectList()
            };

            return View(viewModel);
        }

        // 5. Haber Güncelleme İşlemi
        [HttpPost]
        public async Task<IActionResult> Edit(NewsViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Categories = GetCategorySelectList();
                return View(model);
            }

            var news = _newsRepository.GetById(model.Id);
            if (news == null) return NotFound();

            news.Title = model.Title;
            news.Summary = model.Summary;
            news.Content = model.Content;
            news.CategoryId = model.CategoryId;
            news.IsPublished = model.IsPublished;

            // Yeni bir resim seçildiyse eskisinin yerine yenisini kaydet
            if (model.ImageFile != null)
            {
                news.ImageUrl = await SaveImageAsync(model.ImageFile);
            }

            _newsRepository.Update(news);
            _newsRepository.Save();

            TempData["Success"] = "Haber başarıyla güncellendi.";
            return RedirectToAction("Index");
        }

        // 6. Haber Silme İşlemi
        public IActionResult Delete(int id)
        {
            var news = _newsRepository.GetById(id);
            if (news == null) return NotFound();

            _newsRepository.Delete(news);
            _newsRepository.Save();

            TempData["Success"] = "Haber silindi.";
            return RedirectToAction("Index");
        }

        // 7. AJAX METODU: Sayfa yenilenmeden haberin Yayın/Taslak durumunu değiştirir
        [HttpPost]
        public IActionResult TogglePublish(int id)
        {
            var news = _newsRepository.GetById(id);
            if (news == null)
            {
                return Json(new { success = false, message = "Haber bulunamadı." });
            }

            news.IsPublished = !news.IsPublished;
            _newsRepository.Update(news);
            _newsRepository.Save();

            return Json(new { success = true, isPublished = news.IsPublished });
        }

        // Yardımcı Metot 1: Aktif kategorileri Dropdown listesine çevirir
        private List<SelectListItem> GetCategorySelectList()
        {
            return _categoryRepository.GetAll()
                .Where(c => c.IsActive)
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.Name
                }).ToList();
        }

        // Yardımcı Metot 2: Görseli wwwroot/uploads/news klasörüne benzersiz isimle kaydeder
        private async Task<string?> SaveImageAsync(IFormFile? file)
        {
            if (file == null || file.Length == 0) return null;

            string uploadFolder = Path.Combine(_env.WebRootPath, "uploads", "news");
            if (!Directory.Exists(uploadFolder))
            {
                Directory.CreateDirectory(uploadFolder);
            }

            string extension = Path.GetExtension(file.FileName);
            string uniqueFileName = $"{Guid.NewGuid()}{extension}";
            string filePath = Path.Combine(uploadFolder, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(fileStream);
            }

            return $"/uploads/news/{uniqueFileName}";
        }
    }
}