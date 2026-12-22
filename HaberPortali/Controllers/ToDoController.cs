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
    public class ToDoController : Controller
    {
        private readonly ToDoRepository _toDoRepository;
        private readonly UserManager<AppUser> _userManager;
        private readonly IMapper _mapper;
        private readonly IHubContext<NewsHub> _hubContext;

        public ToDoController(
            ToDoRepository toDoRepository,
            UserManager<AppUser> userManager,
            IMapper mapper,
            IHubContext<NewsHub> hubContext)
        {
            _toDoRepository = toDoRepository;
            _userManager = userManager;
            _mapper = mapper;
            _hubContext = hubContext;
        }

        public async Task<IActionResult> Index(string? filter)
        {
            var list = await _toDoRepository.GetAllWithUserAsync();

            if (filter == "pending")
                list = list.Where(t => !t.IsCompleted).ToList();
            else if (filter == "completed")
                list = list.Where(t => t.IsCompleted).ToList();

            ViewBag.Filter = filter;
            var model = _mapper.Map<List<ToDoViewModel>>(list);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View(new ToDoViewModel
            {
                Priority = "Orta",
                DueDate = DateTime.Today.AddDays(1),
                Users = await GetStaffSelectListAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ToDoViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Users = await GetStaffSelectListAsync(model.UserId);
                return View(model);
            }

            var todo = _mapper.Map<ToDo>(model);
            todo.UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;
            todo.CreatedAt = DateTime.Now;

            await _toDoRepository.AddAsync(todo);
            await _toDoRepository.SaveChangesAsync();

            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                message = $"Yeni görev eklendi: {todo.Title}",
                type = "todo",
                time = DateTime.Now.ToString("HH:mm")
            });

            TempData["Success"] = "Görev eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var todo = await _toDoRepository.GetByIdAsync(id);
            if (todo == null)
                return NotFound();

            var model = _mapper.Map<ToDoViewModel>(todo);
            model.Users = await GetStaffSelectListAsync(todo.UserId);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ToDoViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
            {
                model.Users = await GetStaffSelectListAsync(model.UserId);
                return View(model);
            }

            var existing = await _toDoRepository.GetByIdAsync(id);
            if (existing == null)
                return NotFound();

            _mapper.Map(model, existing);
            existing.UserId = string.IsNullOrWhiteSpace(model.UserId) ? null : model.UserId;

            _toDoRepository.Update(existing);
            await _toDoRepository.SaveChangesAsync();

            TempData["Success"] = "Görev güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var todo = await _toDoRepository.GetByIdAsync(id);
            if (todo == null)
                return NotFound();

            _toDoRepository.Delete(todo);
            await _toDoRepository.SaveChangesAsync();

            TempData["Success"] = "Görev silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleComplete(int id)
        {
            var todo = await _toDoRepository.GetByIdAsync(id);
            if (todo == null)
                return Json(new { success = false, message = "Görev bulunamadı." });

            todo.IsCompleted = !todo.IsCompleted;
            _toDoRepository.Update(todo);
            await _toDoRepository.SaveChangesAsync();

            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                message = todo.IsCompleted
                    ? $"Görev tamamlandı: {todo.Title}"
                    : $"Görev tekrar açıldı: {todo.Title}",
                type = "todo",
                time = DateTime.Now.ToString("HH:mm")
            });

            return Json(new { success = true, isCompleted = todo.IsCompleted });
        }

        private async Task<List<SelectListItem>> GetStaffSelectListAsync(string? selectedId = null)
        {
            var admins = await _userManager.GetUsersInRoleAsync("Admin");
            var editors = await _userManager.GetUsersInRoleAsync("Editor");

            return admins.Concat(editors)
                .DistinctBy(u => u.Id)
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} ({u.Email})",
                    Selected = selectedId != null && u.Id == selectedId
                }).ToList();
        }
    }
}