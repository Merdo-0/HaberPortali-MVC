using HaberPortali.Models.Entities;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaberPortali.Controllers
{
    [Authorize]
    public class CategoryController : Controller
    {
        private readonly IRepository<Category> _categoryRepository;
        private readonly IRepository<News> _newsRepository;

        public CategoryController(IRepository<Category> categoryRepository, IRepository<News> newsRepository)
        {
            _categoryRepository = categoryRepository;
            _newsRepository = newsRepository;
        }

        // Kategorileri Listeleme
        public IActionResult Index()
        {
            var categories = _categoryRepository.GetAll();
            return View(categories);
        }

        // Yeni Kategori Ekleme Sayfası (Formu Gösterir)
        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        // Yeni Kategori Kaydetme İşlemi (Formdan Gelen Veriyi Yazar)
        [HttpPost]
        public IActionResult Create(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _categoryRepository.Add(category);
            _categoryRepository.Save();
            TempData["Success"] = "Kategori başarıyla eklendi.";
            return RedirectToAction("Index");
        }

        // Kategori Düzenleme Sayfası
        [HttpGet]
        public IActionResult Edit(int id)
        {
            var category = _categoryRepository.GetById(id);
            if (category == null) return NotFound();
            return View(category);
        }

        // Kategori Güncelleme İşlemi
        [HttpPost]
        public IActionResult Edit(Category category)
        {
            if (!ModelState.IsValid)
            {
                return View(category);
            }

            _categoryRepository.Update(category);
            _categoryRepository.Save();
            TempData["Success"] = "Kategori güncellendi.";
            return RedirectToAction("Index");
        }

        // Kategori Silme İşlemi
        public IActionResult Delete(int id)
        {
            var category = _categoryRepository.GetById(id);
            if (category == null) return NotFound();

            // İçinde haber bulunan kategori silinirse veritabanı hatası oluşmasın diye kontrol ediyoruz
            bool hasNews = _newsRepository.GetAll().Any(n => n.CategoryId == id);
            if (hasNews)
            {
                TempData["Error"] = "Bu kategoriye ait haberler bulunduğu için silinemez! Önce ilgili haberleri silin veya kategorisini değiştirin.";
                return RedirectToAction("Index");
            }

            _categoryRepository.Delete(category);
            _categoryRepository.Save();
            TempData["Success"] = "Kategori silindi.";
            return RedirectToAction("Index");
        }
    }
}