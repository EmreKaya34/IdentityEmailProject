using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    // "Şifremi Unuttum" → e-postaya tek kullanımlık, 1 saat geçerli şifre yenileme bağlantısı
    public class PasswordController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MailService _mailService;
        private readonly ILogger<PasswordController> _logger;

        public PasswordController(UserManager<AppUser> userManager, MailService mailService, ILogger<PasswordController> logger)
        {
            _userManager = userManager;
            _mailService = mailService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Forgot()
        {
            return View(new ForgotPasswordViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Forgot(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Aynı e-postaya bağlı birden fazla hesap olabilir; her birine ayrı bağlantı gönderilir
            var normalized = _userManager.NormalizeEmail(model.Email!);
            var users = await _userManager.Users.Where(u => u.NormalizedEmail == normalized).ToListAsync();

            foreach (var user in users)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var link = Url.Action("Reset", "Password", new { userId = user.Id, code }, Request.Scheme)!;

                try
                {
                    await _mailService.SendPasswordResetAsync(user.Email!, user.UserName!, link);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Şifre yenileme e-postası gönderilemedi");
                    ModelState.AddModelError("", "E-posta gönderilemedi. Lütfen biraz sonra tekrar deneyin.");
                    return View(model);
                }
            }

            // Kayıtlı olsun olmasın aynı mesaj gösterilir (hangi adreslerin kayıtlı olduğu öğrenilemesin)
            ViewBag.SentTo = model.Email;
            return View("ForgotSent");
        }

        [HttpGet]
        public async Task<IActionResult> Reset(string? userId, string? code)
        {
            var (user, token) = await ResolveAsync(userId, code);
            if (user == null || token == null ||
                !await _userManager.VerifyUserTokenAsync(user, _userManager.Options.Tokens.PasswordResetTokenProvider,
                                                         UserManager<AppUser>.ResetPasswordTokenPurpose, token))
            {
                return View("ResetInvalid");
            }

            return View(new ResetPasswordViewModel { UserId = userId, Token = code });
        }

        [HttpPost]
        public async Task<IActionResult> Reset(ResetPasswordViewModel model)
        {
            var (user, token) = await ResolveAsync(model.UserId, model.Token);
            if (user == null || token == null)
                return View("ResetInvalid");

            if (!ModelState.IsValid)
                return View(model);

            var result = await _userManager.ResetPasswordAsync(user, token, model.Password!);
            if (!result.Succeeded)
            {
                // Bağlantı bu arada kullanılmış veya süresi dolmuş olabilir
                if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
                    return View("ResetInvalid");

                foreach (var error in result.Errors)
                    ModelState.AddModelError("", error.Description);
                return View(model);
            }

            // Bağlantıya e-postadan ulaşıldığı için adres de doğrulanmış olur
            if (!user.EmailConfirmed)
            {
                user.EmailConfirmed = true;
                user.ValidCode = null;
                await _userManager.UpdateAsync(user);
            }

            // Kilitliyse kilidi kaldır
            await _userManager.SetLockoutEndDateAsync(user, null);
            await _userManager.ResetAccessFailedCountAsync(user);

            TempData["Success"] = "Şifreniz güncellendi. Yeni şifrenizle giriş yapabilirsiniz.";
            return RedirectToAction("SignIn", "Login");
        }

        private async Task<(AppUser? user, string? token)> ResolveAsync(string? userId, string? code)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(code))
                return (null, null);

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
            }
            catch (FormatException)
            {
                return (null, null);
            }

            var user = await _userManager.FindByIdAsync(userId);
            return (user, token);
        }
    }
}
