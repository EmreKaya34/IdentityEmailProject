using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    // 6 haneli e-posta doğrulama kodu ekranı.
    // Hangi kullanıcının doğrulanacağı TempData["UserName"] içinde taşınır;
    // bu değer yalnızca kayıt olunca veya doğru şifreyle giriş denenince yazılır.
    public class ConfirmMailController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MailService _mailService;

        public ConfirmMailController(UserManager<AppUser> userManager, MailService mailService)
        {
            _userManager = userManager;
            _mailService = mailService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetPendingUserAsync();
            if (user == null || user.EmailConfirmed)
            {
                TempData.Remove("UserName");
                return RedirectToAction("SignIn", "Login");
            }

            ViewBag.MaskedEmail = MaskEmail(user.Email);
            ViewBag.CodeSent = TempData["CodeSent"] as bool? ?? false;
            ViewBag.Info = TempData["Info"] as string;
            return View(new ConfirmMailViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ConfirmMailViewModel model)
        {
            var user = await GetPendingUserAsync();
            if (user == null)
                return RedirectToAction("SignIn", "Login");

            ViewBag.MaskedEmail = MaskEmail(user.Email);

            if (!user.EmailConfirmed)
            {
                if (!int.TryParse(model.Code, out var code) || user.ValidCode != code)
                {
                    ViewBag.Error = "Girdiğiniz kod hatalı. Lütfen tekrar deneyin.";
                    return View(model);
                }

                user.EmailConfirmed = true;
                user.ValidCode = null;
                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    ViewBag.Error = string.Join(" ", result.Errors.Select(e => e.Description));
                    return View(model);
                }
            }

            TempData.Remove("UserName");
            ViewBag.Confirmed = true;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResendCode()
        {
            var user = await GetPendingUserAsync();
            if (user == null || user.EmailConfirmed || string.IsNullOrEmpty(user.Email))
                return Json(new { success = false, message = "Oturum süresi doldu. Lütfen tekrar giriş yapın." });

            user.ValidCode = MailService.CreateValidCode();
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return Json(new { success = false, message = "Yeni kod oluşturulamadı." });

            try
            {
                await _mailService.SendValidCodeAsync(user.Email, user.ValidCode.Value);
            }
            catch (Exception)
            {
                return Json(new { success = false, message = "E-posta gönderilemedi. Lütfen daha sonra tekrar deneyin." });
            }

            return Json(new { success = true });
        }

        private async Task<AppUser?> GetPendingUserAsync()
        {
            // Peek: sayfa yenilense de değer kaybolmasın
            var userName = TempData.Peek("UserName") as string;
            if (string.IsNullOrEmpty(userName))
                return null;

            return await _userManager.FindByNameAsync(userName);
        }

        // ahmet.yilmaz@gmail.com → a***z@gmail.com
        private static string MaskEmail(string? email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains('@'))
                return email ?? "";

            var parts = email.Split('@', 2);
            var name = parts[0];
            if (name.Length == 0)
                return email;

            var visible = name.Length <= 2 ? name[..1] : name[0] + "***" + name[^1];
            return visible + "@" + parts[1];
        }
    }
}
