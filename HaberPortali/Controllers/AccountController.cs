using HaberPortali.Hubs;
using HaberPortali.Models.Entities;
using HaberPortali.Models.ViewModels;
using HaberPortali.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HaberPortali.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly BookmarkRepository _bookmarkRepository;
        private readonly IWebHostEnvironment _env;
        private readonly IHubContext<NewsHub> _hubContext;

        public AccountController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            BookmarkRepository bookmarkRepository,
            IWebHostEnvironment env,
            IHubContext<NewsHub> hubContext)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _bookmarkRepository = bookmarkRepository;
            _env = env;
            _hubContext = hubContext;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                var currentUser = await _userManager.GetUserAsync(User);
                if (currentUser != null &&
                    (await _userManager.IsInRoleAsync(currentUser, "Admin") ||
                     await _userManager.IsInRoleAsync(currentUser, "Editor")))
                {
                    return RedirectToAction("Index", "Admin");
                }
                return RedirectToAction("Index", "Home");
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.FindByEmailAsync(model.Email.Trim())
                       ?? await _userManager.FindByNameAsync(model.Email.Trim());

            if (user == null)
            {
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                if (await _userManager.IsInRoleAsync(user, "Admin") ||
                    await _userManager.IsInRoleAsync(user, "Editor"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                return RedirectToAction("Index", "Home");
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Çok fazla hatalı deneme yapıldı. Hesabınız 5 dakika kilitlendi.");
                return View(model);
            }

            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = new AppUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FullName = model.FullName.Trim(),
                EmailConfirmed = true,
                CreatedAt = DateTime.Now
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Uye");
            await _signInManager.SignInAsync(user, isPersistent: false);

            // Admin paneline canlı SignalR bildirimi
            await _hubContext.Clients.Group("Admins").SendAsync("ReceiveNotification", new
            {
                message = $"Yeni üye kayıt oldu: {user.FullName}",
                type = "user",
                time = DateTime.Now.ToString("HH:mm")
            });

            TempData["Success"] = "Aramıza hoş geldiniz! Üyeliğiniz başarıyla oluşturuldu.";
            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        // Vizedeki sürekli Login'e atma sorununu çözen ayrı Yetkisiz Erişim sayfası
        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Bio = user.Bio,
                ProfileImageUrl = user.ProfileImageUrl,
                CreatedAt = user.CreatedAt,
                Roles = (await _userManager.GetRolesAsync(user)).ToList(),
                Bookmarks = await _bookmarkRepository.GetByUserIdAsync(user.Id)
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            if (!ModelState.IsValid)
            {
                model.Email = user.Email ?? string.Empty;
                model.ProfileImageUrl = user.ProfileImageUrl;
                model.CreatedAt = user.CreatedAt;
                model.Roles = (await _userManager.GetRolesAsync(user)).ToList();
                model.Bookmarks = await _bookmarkRepository.GetByUserIdAsync(user.Id);
                return View(model);
            }

            user.FullName = model.FullName.Trim();
            user.Bio = model.Bio?.Trim();

            if (model.ProfileImageFile != null && model.ProfileImageFile.Length > 0)
            {
                var (url, error) = await SaveProfileImageAsync(model.ProfileImageFile);
                if (error != null)
                {
                    ModelState.AddModelError(nameof(model.ProfileImageFile), error);
                    model.Email = user.Email ?? string.Empty;
                    model.ProfileImageUrl = user.ProfileImageUrl;
                    model.CreatedAt = user.CreatedAt;
                    model.Roles = (await _userManager.GetRolesAsync(user)).ToList();
                    model.Bookmarks = await _bookmarkRepository.GetByUserIdAsync(user.Id);
                    return View(model);
                }

                DeleteOldUpload(user.ProfileImageUrl);
                user.ProfileImageUrl = url;
            }

            var updateResult = await _userManager.UpdateAsync(user);
            if (updateResult.Succeeded)
            {
                TempData["Success"] = "Profil bilgileriniz güncellendi.";
            }
            else
            {
                TempData["Error"] = string.Join(" ", updateResult.Errors.Select(e => e.Description));
            }

            return RedirectToAction(nameof(Profile));
        }

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return RedirectToAction(nameof(Login));

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            await _signInManager.RefreshSignInAsync(user);
            TempData["Success"] = "Şifreniz başarıyla değiştirildi.";
            return RedirectToAction(nameof(Profile));
        }

        private async Task<(string? Url, string? Error)> SaveProfileImageAsync(IFormFile file)
        {
            var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowed.Contains(ext))
                return (null, "Sadece JPG, PNG veya WEBP formatında fotoğraf yükleyebilirsiniz.");

            if (file.Length > 3 * 1024 * 1024)
                return (null, "Profil fotoğrafı en fazla 3 MB olabilir.");

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var folder = Path.Combine(webRoot, "uploads", "profiles");
            Directory.CreateDirectory(folder);

            var uniqueName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(folder, uniqueName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return ($"/uploads/profiles/{uniqueName}", null);
        }

        private void DeleteOldUpload(string? url)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("/uploads/profiles/", StringComparison.OrdinalIgnoreCase))
                return;

            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var fullPath = Path.Combine(webRoot, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }
    }
}