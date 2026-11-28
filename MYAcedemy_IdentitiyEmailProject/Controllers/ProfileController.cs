using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    // Profilim: ad / soyad / hakkımda, profil fotoğrafı ve şifre değiştirme
    [Authorize]
    public class ProfileController : Controller
    {
        private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly MessageService _messageService;
        private readonly IWebHostEnvironment _env;

        public ProfileController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager,
                                 MessageService messageService, IWebHostEnvironment env)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _messageService = messageService;
            _env = env;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await CurrentUserAsync();
            return await PageAsync(user, new ProfileInfoViewModel
            {
                Name = user.Name,
                Surname = user.Surname,
                Description = user.Description
            }, new ChangePasswordViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> UpdateInfo([Bind(Prefix = "Info")] ProfileInfoViewModel info)
        {
            var user = await CurrentUserAsync();
            if (!ModelState.IsValid)
                return await PageAsync(user, info, new ChangePasswordViewModel(), "info");

            user.Name = info.Name!.Trim();
            user.Surname = info.Surname!.Trim();
            user.Description = string.IsNullOrWhiteSpace(info.Description) ? null : info.Description.Trim();

            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("Info", e.Description);
                return await PageAsync(user, info, new ChangePasswordViewModel(), "info");
            }

            Toast("Profil bilgileriniz güncellendi.", "bi-person-check");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UploadPhoto(IFormFile? photo)
        {
            var user = await CurrentUserAsync();

            if (photo == null || photo.Length == 0)
                return PhotoError("Lütfen bir fotoğraf seçin.");
            if (photo.Length > MaxPhotoBytes)
                return PhotoError("Fotoğraf en fazla 2 MB olabilir.");

            var ext = Path.GetExtension(photo.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(ext) || !photo.ContentType.StartsWith("image/"))
                return PhotoError("Yalnızca JPG, PNG, WEBP veya GIF yükleyebilirsiniz.");

            // Dosya adı kullanıcıdan alınmaz; rastgele ad verilir
            var folder = Path.Combine(_env.WebRootPath, "uploads", "profile");
            Directory.CreateDirectory(folder);
            var fileName = $"{Guid.NewGuid():N}{ext}";
            await using (var stream = System.IO.File.Create(Path.Combine(folder, fileName)))
            {
                await photo.CopyToAsync(stream);
            }

            DeleteOldPhoto(user.ImageUrl);
            user.ImageUrl = $"/uploads/profile/{fileName}";
            await _userManager.UpdateAsync(user);

            Toast("Profil fotoğrafınız güncellendi.", "bi-camera");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> RemovePhoto()
        {
            var user = await CurrentUserAsync();
            DeleteOldPhoto(user.ImageUrl);
            user.ImageUrl = null;
            await _userManager.UpdateAsync(user);

            Toast("Profil fotoğrafı kaldırıldı.", "bi-person-circle");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordViewModel password)
        {
            var user = await CurrentUserAsync();
            var info = new ProfileInfoViewModel { Name = user.Name, Surname = user.Surname, Description = user.Description };

            if (!ModelState.IsValid)
                return await PageAsync(user, info, password, "password");

            var result = await _userManager.ChangePasswordAsync(user, password.CurrentPassword!, password.NewPassword!);
            if (!result.Succeeded)
            {
                foreach (var e in result.Errors) ModelState.AddModelError("Password", e.Description);
                return await PageAsync(user, info, new ChangePasswordViewModel(), "password");
            }

            // Güvenlik damgası değişti; oturumu yenile ki kullanıcı çıkış yapmak zorunda kalmasın
            await _signInManager.RefreshSignInAsync(user);
            Toast("Şifreniz başarıyla güncellendi.", "bi-shield-check");
            return RedirectToAction(nameof(Index));
        }

        private async Task<AppUser> CurrentUserAsync() => (await _userManager.GetUserAsync(User))!;

        private async Task<IActionResult> PageAsync(AppUser user, ProfileInfoViewModel info, ChangePasswordViewModel password, string activeForm = "")
        {
            var model = new ProfilePageViewModel
            {
                User = user,
                Info = info,
                Password = password,
                Counts = await _messageService.GetCountsAsync(user.Email!),
                ActiveForm = activeForm
            };
            ViewData["Title"] = "Profilim";
            ViewData["ActiveMenu"] = "profile";
            return View("Index", model);
        }

        private IActionResult PhotoError(string message)
        {
            Toast(message, "bi-exclamation-circle");
            return RedirectToAction(nameof(Index));
        }

        private void DeleteOldPhoto(string? imageUrl)
        {
            // Yalnızca bizim yüklediğimiz dosyalar silinir
            if (string.IsNullOrEmpty(imageUrl) || !imageUrl.StartsWith("/uploads/profile/")) return;
            var path = Path.Combine(_env.WebRootPath, imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
        }

        private void Toast(string text, string icon)
        {
            TempData["Toast"] = text;
            TempData["ToastIcon"] = icon;
        }
    }
}
