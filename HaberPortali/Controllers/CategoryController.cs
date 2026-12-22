using System.Globalization;
using System.Text.RegularExpressions;
using AutoMapper;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaberPortali.Controllers
{
    [Authorize(Roles = "Admin,Editor")]
    public class CategoryController : Controller
    {
        private readonly CategoryRepository _categoryRepository;
        private readonly NewsRepository _newsRepository;
        private readonly IMapper _mapper;

        public CategoryController(
            CategoryRepository categoryRepository,
            NewsRepository newsRepository,
            IMapper mapper)
        {
            _categoryRepository = categoryRepository;
            _newsRepository = newsRepository;
            _mapper = mapper;
        }

        public async Task<IActionResult> Index()
        {
            var categories = await _categoryRepository.GetAllWithNewsCountAsync();
            var model = _mapper.Map<List<CategoryViewModel>>(categories);
            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryViewModel { IsActive = true, ColorClass = "bg-primary" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var category = _mapper.Map<Category>(model);
            category.Slug = string.IsNullOrWhiteSpace(model.Slug)
                ? GenerateSlug(model.Name)
                : GenerateSlug(model.Slug);

            await _categoryRepository.AddAsync(category);
            await _categoryRepository.SaveChangesAsync();

            TempData["Success"] = $"'{category.Name}' kategorisi başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

            var model = _mapper.Map<CategoryViewModel>(category);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoryViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var existing = await _categoryRepository.GetByIdAsync(id);
            if (existing == null)
                return NotFound();

            _mapper.Map(model, existing);
            existing.Slug = string.IsNullOrWhiteSpace(model.Slug)
                ? GenerateSlug(model.Name)
                : GenerateSlug(model.Slug);

            _categoryRepository.Update(existing);
            await _categoryRepository.SaveChangesAsync();

            TempData["Success"] = $"'{existing.Name}' kategorisi güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return NotFound();

            if (await _newsRepository.AnyAsync(n => n.CategoryId == id))
            {
                TempData["Error"] = $"'{category.Name}' kategorisine bağlı haberler olduğu için silinemez. Önce haberlerin kategorisini değiştirin.";
                return RedirectToAction(nameof(Index));
            }

            _categoryRepository.Delete(category);
            await _categoryRepository.SaveChangesAsync();

            TempData["Success"] = $"'{category.Name}' kategorisi silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var category = await _categoryRepository.GetByIdAsync(id);
            if (category == null)
                return Json(new { success = false, message = "Kategori bulunamadı." });

            category.IsActive = !category.IsActive;
            _categoryRepository.Update(category);
            await _categoryRepository.SaveChangesAsync();

            return Json(new { success = true, isActive = category.IsActive });
        }

        private static string GenerateSlug(string text)
        {
            var s = text.Trim().ToLower(new CultureInfo("tr-TR"));
            s = s.Replace("ğ", "g").Replace("ü", "u").Replace("ş", "s")
                 .Replace("ı", "i").Replace("ö", "o").Replace("ç", "c");
            s = Regex.Replace(s, @"[^a-z0-9\s-]", "");
            s = Regex.Replace(s, @"\s+", "-").Trim('-');
            return string.IsNullOrWhiteSpace(s) ? "kategori" : s;
        }
    }
}