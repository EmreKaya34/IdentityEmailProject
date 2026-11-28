using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Helpers;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    // Genel bakış: tüm sayılar ve grafikler oturum açan kullanıcının gerçek mesajlarından hesaplanır
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly MessageService _messageService;

        public DashboardController(EmailContext context, UserManager<AppUser> userManager, MessageService messageService)
        {
            _context = context;
            _userManager = userManager;
            _messageService = messageService;
        }

        public async Task<IActionResult> Index()
        {
            var user = (await _userManager.GetUserAsync(User))!;
            var email = user.Email!;
            var today = DateTime.Today;
            var from = today.AddDays(-29);

            var inbox = _messageService.Inbox(email);
            var sent = _messageService.Sent(email);

            var model = new DashboardViewModel
            {
                User = user,
                Counts = await _messageService.GetCountsAsync(email),
                TodayReceived = await inbox.CountAsync(m => m.SendDate >= today),
                WeekSent = await sent.CountAsync(m => m.SendDate >= today.AddDays(-6)),
                StarredUnread = await inbox.CountAsync(m => m.IsStarredByReceiver && !m.IsRead)
            };
            model.ReceivedTotal = model.Counts.Inbox;

            // Son gelen 5 mesaj
            var recent = await inbox.Include(m => m.Category).OrderByDescending(m => m.SendDate).Take(5).ToListAsync();
            var recentPeople = await _messageService.UsersByEmailAsync(recent.Select(m => m.SenderEmail));
            model.Recent = recent.Select(m =>
            {
                recentPeople.TryGetValue(m.SenderEmail, out var p);
                return new MessageRowViewModel
                {
                    Message = m,
                    Side = MessageSide.Receiver,
                    CounterpartEmail = m.SenderEmail,
                    CounterpartName = p != null ? MailHelper.FullName(p) : m.SenderEmail,
                    CounterpartImage = p?.ImageUrl,
                    Unread = !m.IsRead,
                    Snippet = MailHelper.Snippet(m.MessageDetail, 90),
                    Url = Url.Action("Detail", "Message", new { id = m.MessageId, folder = Folders.Inbox }) ?? ""
                };
            }).ToList();

            // Kategorilere göre dağılım (gelen + gönderilen)
            var categoryIds = await inbox.Select(m => m.CategoryId).ToListAsync();
            categoryIds.AddRange(await sent.Select(m => m.CategoryId).ToListAsync());
            var byCategory = categoryIds.GroupBy(id => id)
                .Select(g => new { CategoryId = g.Key, Count = g.Count() })
                .ToList();
            var categoryNames = await _context.Categories.ToDictionaryAsync(c => c.CategoryId, c => c.CategoryName);
            model.CategoryStats = byCategory
                .Select(x => new CategoryStat
                {
                    CategoryId = x.CategoryId,
                    Name = x.CategoryId.HasValue && categoryNames.TryGetValue(x.CategoryId.Value, out var n) ? n : "Kategorisiz",
                    Count = x.Count,
                    Color = MailHelper.CategoryColor(x.CategoryId)
                })
                .OrderByDescending(x => x.Count).ToList();

            // En sık yazışılan kişiler (gelen mesajların göndereni + gönderilenlerin alıcısı)
            var contactEmails = await inbox.Select(m => m.SenderEmail).ToListAsync();
            contactEmails.AddRange(await sent.Where(m => m.ReceiverEmail != null).Select(m => m.ReceiverEmail!).ToListAsync());
            var contactCounts = contactEmails
                .Where(e => !string.Equals(e, email, StringComparison.OrdinalIgnoreCase))
                .GroupBy(e => e.ToLowerInvariant())
                .Select(g => new { Email = g.First(), Count = g.Count() })
                .OrderByDescending(x => x.Count).Take(5)
                .ToList();
            var contactPeople = await _messageService.UsersByEmailAsync(contactCounts.Select(c => c.Email));
            model.TopContacts = contactCounts.Select(c =>
            {
                contactPeople.TryGetValue(c.Email, out var p);
                return new ContactStat
                {
                    Email = c.Email,
                    Name = p != null ? MailHelper.FullName(p) : c.Email,
                    Image = p?.ImageUrl,
                    Count = c.Count
                };
            }).ToList();

            // Son 30 günün günlük trafiği
            var receivedDates = await inbox.Where(m => m.SendDate >= from).Select(m => m.SendDate).ToListAsync();
            var sentDates = await sent.Where(m => m.SendDate >= from).Select(m => m.SendDate).ToListAsync();
            for (var d = from; d <= today; d = d.AddDays(1))
            {
                model.TrafficLabels.Add(d.ToString("d MMM", MailHelper.Tr));
                model.TrafficReceived.Add(receivedDates.Count(x => x.Date == d));
                model.TrafficSent.Add(sentDates.Count(x => x.Date == d));
            }

            ViewData["Title"] = "Dashboard";
            ViewData["ActiveMenu"] = "dashboard";
            return View(model);
        }
    }
}
