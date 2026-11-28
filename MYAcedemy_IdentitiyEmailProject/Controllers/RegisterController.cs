using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;


namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MailService _mailService;

        public RegisterController(UserManager<AppUser> userManager, MailService mailService)
        {
            _userManager = userManager;
            _mailService = mailService;
        }

        [HttpGet]
        public IActionResult SignUp()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SignUp(UserRegisterViewModel userRegisterViewModel)
        {
            if (!ModelState.IsValid)
            {
                return View(userRegisterViewModel);
            }

            // Gelen Kutusu e-posta adresine göre çalıştığı için her adres tek bir hesaba ait olmalı
            var normalizedEmail = _userManager.NormalizeEmail(userRegisterViewModel.Email!);
            if (await _userManager.Users.AnyAsync(u => u.NormalizedEmail == normalizedEmail))
            {
                ModelState.AddModelError("", "Bu e-posta adresiyle kayıtlı bir hesap zaten var. Giriş yapabilir veya \"Şifremi unuttum\" ile şifrenizi yenileyebilirsiniz.");
                return View(userRegisterViewModel);
            }

            int validCode = MailService.CreateValidCode();

            AppUser appUser = new AppUser()
            {
                Name = userRegisterViewModel.Name,
                Surname = userRegisterViewModel.Surname,
                UserName = userRegisterViewModel.UserName,
                Email = userRegisterViewModel.Email,
                ValidCode = validCode
            };

            var result = await _userManager.CreateAsync(appUser, userRegisterViewModel.Password!);

            if (result.Succeeded)
            {
                // Doğrulama sayfası hangi kullanıcıyı doğrulayacağını buradan okur
                TempData["UserName"] = appUser.UserName;

                try
                {
                    await _mailService.SendValidCodeAsync(appUser.Email!, validCode);
                    TempData["CodeSent"] = true;
                }
                catch (Exception)
                {
                    TempData["Info"] = "Doğrulama kodu e-postası gönderilemedi. \"Tekrar gönder\" ile yeni bir kod isteyebilirsiniz.";
                }

                return RedirectToAction("Index", "ConfirmMail");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError("", error.Description);
            }

            return View(userRegisterViewModel);
        }

        // Kayıt formundaki anlık "kullanıcı adı müsait mi?" kontrolü
        [HttpGet]
        public async Task<IActionResult> CheckUserName(string? userName)
        {
            if (string.IsNullOrWhiteSpace(userName))
                return Json(new { available = false });

            var user = await _userManager.FindByNameAsync(userName.Trim());
            return Json(new { available = user == null });
        }
    }
}
