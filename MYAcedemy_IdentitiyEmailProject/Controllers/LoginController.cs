using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    public class LoginController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        public LoginController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult SignIn(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Dashboard");

            ViewBag.Success = TempData["Success"] as string;
            return View(new UserLoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost]
        public async Task<IActionResult> SignIn(UserLoginViewModel userLoginViewModel)
        {
            if (!ModelState.IsValid)
                return View(userLoginViewModel);

            // lockoutOnFailure: true → 5 hatalı denemede hesap 5 dakika kilitlenir (Program.cs)
            var result = await _signInManager.PasswordSignInAsync(
                userLoginViewModel.UserName!, userLoginViewModel.Password!, userLoginViewModel.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // Açık yönlendirme (open redirect) saldırısına karşı yalnızca site içi adresler
                if (!string.IsNullOrEmpty(userLoginViewModel.ReturnUrl) && Url.IsLocalUrl(userLoginViewModel.ReturnUrl))
                    return LocalRedirect(userLoginViewModel.ReturnUrl);
                return RedirectToAction("Index", "Dashboard");
            }

            if (result.IsNotAllowed)
            {
                // E-posta doğrulanmamış. Identity bu durumda şifreyi kontrol etmeden döner,
                // bu yüzden doğrulama sayfasına göndermeden önce şifreyi kendimiz kontrol ediyoruz.
                var user = await _userManager.FindByNameAsync(userLoginViewModel.UserName!);
                if (user != null && !user.EmailConfirmed &&
                    await _userManager.CheckPasswordAsync(user, userLoginViewModel.Password!))
                {
                    TempData["UserName"] = user.UserName;
                    TempData["Info"] = "Hesabınız henüz doğrulanmamış. E-postanıza gelen kodu girin ya da \"Tekrar gönder\" ile yeni kod isteyin.";
                    return RedirectToAction("Index", "ConfirmMail");
                }

                ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");
            }
            else if (result.IsLockedOut)
                ModelState.AddModelError("", "Çok fazla hatalı deneme yapıldı. Hesabınız 5 dakika kilitlendi.");
            else
                ModelState.AddModelError("", "Kullanıcı adı veya şifre hatalı.");

            return View(userLoginViewModel);
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            TempData["Success"] = "Oturumunuz kapatıldı. Tekrar görüşmek üzere!";
            return RedirectToAction("SignIn");
        }
    }
}
