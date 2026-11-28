using Microsoft.AspNetCore.Mvc;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    public class ErrorPagesController : Controller
    {
        // 401: oturum açılmadan yetki gerektiren bir isteğe erişim
        public IActionResult Page401()
        {
            return View();
        }

        // 403: oturum açık ama bu kaynağa (ör. başkasının mesajı) erişim izni yok
        public IActionResult Page403()
        {
            return View();
        }

        // 404: sayfa veya mesaj bulunamadı
        public IActionResult Page404()
        {
            return View();
        }

        // Program.cs → UseStatusCodePagesWithReExecute("/ErrorPages/Status/{0}")
        // Uygulamanın döndürdüğü 401 / 403 / 404 durum kodları burada ilgili sayfaya çevrilir.
        public IActionResult Status(int id)
        {
            return id switch
            {
                401 => View("Page401"),
                403 => View("Page403"),
                _ => View("Page404")
            };
        }
    }
}
