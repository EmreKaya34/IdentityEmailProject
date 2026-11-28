using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.ViewComponents.MailLayoutViewComponents
{
    // Sol menü: klasör sayaçları (rozetler) ve veritabanındaki kategoriler
    public class _MailSidebarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly MessageService _messageService;
        private readonly EmailContext _context;

        public _MailSidebarComponentPartial(UserManager<AppUser> userManager, MessageService messageService, EmailContext context)
        {
            _userManager = userManager;
            _messageService = messageService;
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(UserClaimsPrincipal);
            var model = new SidebarViewModel
            {
                ActiveMenu = ViewContext.ViewData["ActiveMenu"] as string ?? "",
                ActiveCategoryId = ViewContext.ViewData["ActiveCategory"] as int?,
                Categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync()
            };

            if (user?.Email != null)
                model.Counts = await _messageService.GetCountsAsync(user.Email);

            return View(model);
        }
    }
}
