using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Helpers;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.ViewComponents.MailLayoutViewComponents
{
    // Üst menü: oturum açan kullanıcının bilgileri ve okunmamış mesaj bildirimleri
    public class _MailNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MessageService _messageService;

        public _MailNavbarComponentPartial(UserManager<AppUser> userManager, MessageService messageService)
        {
            _userManager = userManager;
            _messageService = messageService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            if (user == null || user.Email == null)
                return View(new NavbarViewModel());

            var unreadQuery = _messageService.Inbox(user.Email).Where(m => !m.IsRead);
            var latest = await unreadQuery.OrderByDescending(m => m.SendDate).Take(5).ToListAsync();
            var people = await _messageService.UsersByEmailAsync(latest.Select(m => m.SenderEmail));

            var model = new NavbarViewModel
            {
                FullName = MailHelper.FullName(user),
                UserName = user.UserName ?? "",
                Email = user.Email,
                ImageUrl = user.ImageUrl,
                Unread = await unreadQuery.CountAsync(),
                Query = HttpContext.Request.Query["q"],
                LatestUnread = latest.Select(m =>
                {
                    people.TryGetValue(m.SenderEmail, out var sender);
                    return new MessageRowViewModel
                    {
                        Message = m,
                        CounterpartEmail = m.SenderEmail,
                        CounterpartName = sender != null ? MailHelper.FullName(sender) : m.SenderEmail,
                        CounterpartImage = sender?.ImageUrl,
                        Url = Url.Action("Detail", "Message", new { id = m.MessageId, folder = Folders.Inbox }) ?? ""
                    };
                }).ToList()
            };

            return View(model);
        }
    }
}
