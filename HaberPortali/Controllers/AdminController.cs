using HaberPortali.Models.Entities;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaberPortali.Controllers
{
    [Authorize] // Sadece Cookie ile giriş yapmış yöneticiler erişebilir
    public class AdminController : Controller
    {
        private readonly IRepository<News> _newsRepository;
        private readonly IRepository<Category> _categoryRepository;

        public AdminController(IRepository<News> newsRepository, IRepository<Category> categoryRepository)
        {
            _newsRepository = newsRepository;
            _categoryRepository = categoryRepository;
        }

        public IActionResult Index()
        {
            var allNews = _newsRepository.GetAll(n => n.Category, n => n.User);
            var allCategories = _categoryRepository.GetAll();

            ViewBag.TotalNews = allNews.Count;
            ViewBag.PublishedNews = allNews.Count(n => n.IsPublished);
            ViewBag.TotalCategories = allCategories.Count;

            var recentNews = allNews.OrderByDescending(n => n.CreatedDate).Take(5).ToList();
            return View(recentNews);
        }
    }
}