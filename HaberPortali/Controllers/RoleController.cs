using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RoleController : Controller
    {
        private static readonly string[] CoreRoles = { "Admin", "Editor", "Uye" };

        private readonly RoleManager<AppRole> _roleManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly NewsRepository _newsRepository;

        public RoleController(
            RoleManager<AppRole> roleManager,
            UserManager<AppUser> userManager,
            NewsRepository newsRepository)
        {
            _roleManager = roleManager;
            _userManager = userManager;
            _newsRepository = newsRepository;
        }

        public async Task<IActionResult> Index()
        {
            var roles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var model = new List<RoleViewModel>();

            foreach (var role in roles)
            {
                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);
                model.Add(new RoleViewModel
                {
                    Id = role.Id,
                    Name = role.Name!,
                    Description = role.Description,
                    UserCount = usersInRole.Count,
                    IsCoreRole = CoreRoles.Contains(role.Name)
                });
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new RoleViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(RoleViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var role = new AppRole
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                CreatedAt = DateTime.Now
            };

            var result = await _roleManager.CreateAsync(role);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            TempData["Success"] = $"'{role.Name}' rolü oluşturuldu.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            return View(new RoleViewModel
            {
                Id = role.Id,
                Name = role.Name!,
                Description = role.Description,
                IsCoreRole = CoreRoles.Contains(role.Name)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, RoleViewModel model)
        {
            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            bool isCore = CoreRoles.Contains(role.Name);
            if (!isCore)
            {
                role.Name = model.Name.Trim();
            }
            role.Description = model.Description?.Trim();

            var result = await _roleManager.UpdateAsync(role);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                model.IsCoreRole = isCore;
                return View(model);
            }

            TempData["Success"] = $"'{role.Name}' rolü güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var role = await _roleManager.FindByIdAsync(id);
            if (role == null)
                return NotFound();

            if (CoreRoles.Contains(role.Name))
            {
                TempData["Error"] = $"'{role.Name}' temel sistem rolüdür, silinemez.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _roleManager.DeleteAsync(role);
            if (result.Succeeded)
                TempData["Success"] = $"'{role.Name}' rolü silindi.";
            else
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users.OrderByDescending(u => u.CreatedAt).ToListAsync();
            var allNews = await _newsRepository.GetAllAsync();

            var model = new List<UserWithRolesViewModel>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                model.Add(new UserWithRolesViewModel
                {
                    UserId = user.Id,
                    FullName = user.FullName,
                    Email = user.Email ?? string.Empty,
                    CreatedAt = user.CreatedAt,
                    Roles = roles.ToList(),
                    NewsCount = allNews.Count(n => n.UserId == user.Id)
                });
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> AssignRoles(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
                return NotFound();

            var allRoles = await _roleManager.Roles.OrderBy(r => r.Name).ToListAsync();
            var userRoles = await _userManager.GetRolesAsync(user);

            var model = new AssignRolesViewModel
            {
                UserId = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Roles = allRoles.Select(r => new RoleCheckboxItem
                {
                    RoleName = r.Name!,
                    Description = r.Description,
                    IsSelected = userRoles.Contains(r.Name!)
                }).ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignRoles(AssignRolesViewModel model)
        {
            var user = await _userManager.FindByIdAsync(model.UserId);
            if (user == null)
                return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            var selectedRoles = model.Roles
                .Where(r => r.IsSelected)
                .Select(r => r.RoleName)
                .ToList();

            // Admin kendi Admin rolünü kazara kaldıramasın
            if (user.Id == currentUserId && !selectedRoles.Contains("Admin"))
            {
                selectedRoles.Add("Admin");
                TempData["Error"] = "Kendi Admin yetkinizi kaldıramazsınız.";
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            var toAdd = selectedRoles.Except(currentRoles).ToList();
            var toRemove = currentRoles.Except(selectedRoles).ToList();

            if (toAdd.Count > 0)
                await _userManager.AddToRolesAsync(user, toAdd);

            if (toRemove.Count > 0)
                await _userManager.RemoveFromRolesAsync(user, toRemove);

            if (TempData["Error"] == null)
                TempData["Success"] = $"'{user.FullName}' kullanıcısının rolleri güncellendi.";

            return RedirectToAction(nameof(Users));
        }
    }
}