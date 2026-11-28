using System.ComponentModel.DataAnnotations;
using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Helpers;
using MYAcedemy_IdentitiyEmailProject.Models;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Controllers
{
    // Gelen Kutusu, Gönderilenler, Taslaklar, Yıldızlılar, Arşiv, Çöp Kutusu, mesaj detayı, yeni mesaj ve ekler.
    // Tüm işlemler oturum açan kullanıcının e-posta adresiyle sınırlıdır (MessageService).
    [Authorize]
    public class MessageController : Controller
    {
        private const int PageSize = 10;
        private const int MaxRecipients = 20;

        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly MessageService _messageService;
        private readonly MailService _mailService;
        private readonly AttachmentService _attachmentService;
        private readonly ILogger<MessageController> _logger;

        public MessageController(EmailContext context, UserManager<AppUser> userManager, MessageService messageService,
                                 MailService mailService, AttachmentService attachmentService, ILogger<MessageController> logger)
        {
            _context = context;
            _userManager = userManager;
            _messageService = messageService;
            _mailService = mailService;
            _attachmentService = attachmentService;
            _logger = logger;
        }

        // ================================================================
        // KLASÖRLER
        // ================================================================

        public Task<IActionResult> Inbox(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Inbox, q, category, sort, filter, page);

        public Task<IActionResult> Sent(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Sent, q, category, sort, filter, page);

        public Task<IActionResult> Drafts(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Drafts, q, category, sort, filter, page);

        public Task<IActionResult> Starred(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Starred, q, category, sort, filter, page);

        public Task<IActionResult> Archive(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Archive, q, category, sort, filter, page);

        public Task<IActionResult> Trash(string? q, int? category, string? sort, string? filter, int page = 1) =>
            List(Folders.Trash, q, category, sort, filter, page);

        // Eski adres: /Message/Sendbox → Gönderilenler
        public IActionResult Sendbox() => RedirectToAction(nameof(Sent));

        private async Task<IActionResult> List(string folder, string? q, int? category, string? sort, string? filter, int page)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;

            sort = sort == "old" ? "old" : "new";
            filter = filter is "unread" or "starred" or "attach" ? filter : "all";
            if (folder != Folders.Inbox && filter == "unread") filter = "all";

            var query = _messageService.Folder(folder, email);
            var folderCount = await query.CountAsync();

            // Arama: konu, içerik, gönderen veya alıcı adreslerinde geçen metin
            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim();
                query = query.Where(m => (m.Subject != null && m.Subject.Contains(term)) ||
                                         (m.MessageDetail != null && m.MessageDetail.Contains(term)) ||
                                         m.SenderEmail.Contains(term) ||
                                         (m.ToList != null && m.ToList.Contains(term)) ||
                                         (m.CcList != null && m.CcList.Contains(term)) ||
                                         (m.ReceiverEmail != null && m.ReceiverEmail.Contains(term)));
            }

            if (category.HasValue)
                query = query.Where(m => m.CategoryId == category);

            if (filter == "unread")
                query = query.Where(m => !m.IsRead);
            else if (filter == "starred")
                query = query.Where(m => (m.ReceiverEmail == email && m.IsStarredByReceiver) || (m.SenderEmail == email && m.IsStarredBySender));
            else if (filter == "attach")
                query = query.Where(m => m.Attachments.Any());

            var filteredCount = await query.CountAsync();
            var pageCount = Math.Max(1, (int)Math.Ceiling(filteredCount / (double)PageSize));
            page = Math.Clamp(page, 1, pageCount);

            query = sort == "old" ? query.OrderBy(m => m.SendDate) : query.OrderByDescending(m => m.SendDate);
            var messages = await query.Include(m => m.Category).Include(m => m.Attachments)
                                      .Skip((page - 1) * PageSize).Take(PageSize).ToListAsync();

            var model = new MessageListViewModel
            {
                Folder = folder,
                Rows = await BuildRowsAsync(messages, email, folder),
                Categories = await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
                FolderCount = folderCount,
                FilteredCount = filteredCount,
                UnreadCount = await _messageService.Inbox(email).CountAsync(m => !m.IsRead),
                Query = q,
                CategoryId = category,
                Sort = sort,
                Filter = filter,
                Page = page,
                PageSize = PageSize,
                UserEmail = email
            };

            (model.Title, model.Icon, model.EmptyText) = folder switch
            {
                Folders.Sent => ("Gönderilenler", "bi-send", "Henüz mesaj göndermediniz."),
                Folders.Drafts => ("Taslaklar", "bi-file-earmark-text", "Kaydedilmiş taslağınız yok."),
                Folders.Starred => ("Yıldızlı Mesajlar", "bi-star", "Önemli mesajları yıldızlayarak burada toplayabilirsiniz."),
                Folders.Archive => ("Arşiv", "bi-archive", "Arşivlediğiniz mesajlar burada saklanır."),
                Folders.Trash => ("Çöp Kutusu", "bi-trash3", "Çöp kutunuz boş."),
                _ => ("Gelen Kutusu", "bi-inbox", "Yeni mesajlar geldiğinde burada listelenecek.")
            };

            ViewData["Title"] = model.Title;
            ViewData["ActiveMenu"] = folder;
            ViewData["ActiveCategory"] = folder == Folders.Inbox ? category : null;
            return View("List", model);
        }

        // ================================================================
        // MESAJ DETAYI
        // ================================================================

        public async Task<IActionResult> Detail(int id, string? folder)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;

            var message = await _messageService.FindForUserAsync(id, email);
            if (message == null)
            {
                // Mesaj var ama başkasına ait → 403, hiç yok → 404
                return await _messageService.ExistsAsync(id) ? StatusCode(StatusCodes.Status403Forbidden) : NotFound();
            }

            // Taslaklar detay yerine düzenleme ekranında açılır
            if (message.IsDraft)
                return RedirectToAction(nameof(Compose), new { draftId = message.MessageId });

            folder = Folders.Normalize(folder);
            var side = MessageService.ResolveSide(message, email, folder)!.Value;

            // Gelen mesaj açılınca okundu olarak işaretlenir
            if (side == MessageSide.Receiver && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
            }

            var toList = MailHelper.ParseEmails(message.ToList ?? message.ReceiverEmail);
            var ccList = MailHelper.ParseEmails(message.CcList);
            var bccList = side == MessageSide.Sender ? MailHelper.ParseEmails(message.BccList) : new List<string>();

            var people = await _messageService.UsersByEmailAsync(toList.Concat(ccList).Concat(bccList).Append(message.SenderEmail));
            RecipientView ToView(string e) => people.TryGetValue(e, out var p)
                ? new RecipientView(e, MailHelper.FullName(p), true)
                : new RecipientView(e, e, false);
            people.TryGetValue(message.SenderEmail, out var sender);

            var status = MessageService.StatusOf(message, side);
            var backFolder = status == MessageStatus.Trash ? Folders.Trash
                           : status == MessageStatus.Archived ? Folders.Archive
                           : folder == Folders.Starred ? Folders.Starred
                           : side == MessageSide.Receiver ? Folders.Inbox : Folders.Sent;

            var model = new MessageDetailViewModel
            {
                Message = message,
                Side = side,
                Folder = backFolder,
                Starred = MessageService.IsStarred(message, side),
                Status = status,
                SenderName = sender != null ? MailHelper.FullName(sender) : message.SenderEmail,
                SenderImage = sender?.ImageUrl,
                To = toList.Select(ToView).ToList(),
                Cc = ccList.Select(ToView).ToList(),
                Bcc = bccList.Select(ToView).ToList(),
                CanReplyAll = toList.Concat(ccList).Append(message.SenderEmail)
                                    .Where(e => !string.Equals(e, email, StringComparison.OrdinalIgnoreCase))
                                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1,
                BackUrl = Url.Action(FolderAction(backFolder)) ?? "/Message/Inbox",
                BackTitle = FolderTitle(backFolder)
            };

            // Yan kartta: gelen mesajda gönderen, gönderilende ilk alıcı
            var other = side == MessageSide.Receiver ? message.SenderEmail : toList.FirstOrDefault() ?? message.ReceiverEmail ?? "";
            people.TryGetValue(other, out var otherUser);
            model.OtherEmail = other;
            model.OtherName = otherUser != null ? MailHelper.FullName(otherUser) : other;
            model.OtherImage = otherUser?.ImageUrl;
            model.OtherIsRegistered = otherUser != null;

            ViewData["Title"] = string.IsNullOrWhiteSpace(message.Subject) ? "Mesaj" : message.Subject;
            ViewData["ActiveMenu"] = backFolder;
            return View(model);
        }

        // Ek indirme: yalnızca mesajı görebilen kullanıcı indirebilir
        public async Task<IActionResult> Attachment(int id)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;

            var attachment = await _context.MessageAttachments.Include(a => a.Message).FirstOrDefaultAsync(a => a.MessageAttachmentId == id);
            if (attachment == null)
                return NotFound();
            if (!CanSee(attachment.Message, email))
                return StatusCode(StatusCodes.Status403Forbidden);

            var path = _attachmentService.PathOf(attachment.StoredName);
            if (!System.IO.File.Exists(path))
                return NotFound();

            return PhysicalFile(path, attachment.ContentType, attachment.FileName);
        }

        // ================================================================
        // YENİ MESAJ / TASLAK / YANITLA / TÜMÜNÜ YANITLA / İLET
        // ================================================================

        [HttpGet]
        public async Task<IActionResult> Compose(int? draftId, int? replyTo, int? forwardId, bool replyAll = false, string? to = null)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;
            var model = new ComposeViewModel { ToEmails = to };

            if (draftId.HasValue)
            {
                var draft = await _messageService.Drafts(email).Include(m => m.Attachments).FirstOrDefaultAsync(m => m.MessageId == draftId);
                if (draft == null)
                    return await _messageService.ExistsAsync(draftId.Value) ? StatusCode(StatusCodes.Status403Forbidden) : NotFound();

                model = new ComposeViewModel
                {
                    DraftId = draft.MessageId,
                    ToEmails = draft.ToList,
                    CcEmails = draft.CcList,
                    BccEmails = draft.BccList,
                    Subject = draft.Subject,
                    MessageDetail = draft.MessageDetail,
                    CategoryId = draft.CategoryId,
                    ExistingAttachments = draft.Attachments,
                    KeepAttachmentIds = draft.Attachments.Select(a => a.MessageAttachmentId).ToList(),
                    Mode = "draft"
                };
            }
            else if (replyTo.HasValue || forwardId.HasValue)
            {
                var originalId = (replyTo ?? forwardId)!.Value;
                var original = await _messageService.FindForUserAsync(originalId, email);
                if (original == null || original.IsDraft)
                    return await _messageService.ExistsAsync(originalId) ? StatusCode(StatusCodes.Status403Forbidden) : NotFound();

                var date = WebUtility.HtmlEncode(MailHelper.LongTime(original.SendDate));
                var from = WebUtility.HtmlEncode(original.SenderEmail);
                var body = ContentSanitizer.Sanitize(original.MessageDetail);
                var originalTo = MailHelper.ParseEmails(original.ToList ?? original.ReceiverEmail);
                var originalCc = MailHelper.ParseEmails(original.CcList);
                bool NotMe(string e) => !string.Equals(e, email, StringComparison.OrdinalIgnoreCase);

                if (replyTo.HasValue)
                {
                    var isMine = !NotMe(original.SenderEmail);
                    // Kendi gönderdiğim mesaja yanıt → yine alıcılarına yazılır
                    var toList = isMine ? originalTo : new List<string> { original.SenderEmail };
                    var ccList = new List<string>();
                    if (replyAll)
                    {
                        toList = toList.Concat(originalTo).Where(NotMe).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
                        ccList = originalCc.Where(NotMe).Where(e => !toList.Contains(e, StringComparer.OrdinalIgnoreCase)).ToList();
                    }

                    model.ToEmails = MailHelper.JoinEmails(toList);
                    model.CcEmails = MailHelper.JoinEmails(ccList);
                    model.Subject = MailHelper.WithPrefix("Ynt:", original.Subject);
                    model.MessageDetail = "<p><br></p>" +
                        $"<p class=\"cmp-quote\">{date} tarihinde {from} yazdı:</p><blockquote>{body}</blockquote>";
                    model.Mode = replyAll ? "replyAll" : "reply";
                }
                else
                {
                    model.ToEmails = null;
                    model.Subject = MailHelper.WithPrefix("İlt:", original.Subject);
                    model.MessageDetail = "<p><br></p><p>---------- İletilen mesaj ----------<br>" +
                        $"Kimden: {from}<br>Kime: {WebUtility.HtmlEncode(string.Join(", ", originalTo))}<br>" +
                        (originalCc.Any() ? $"CC: {WebUtility.HtmlEncode(string.Join(", ", originalCc))}<br>" : "") +
                        $"Tarih: {date}<br>Konu: {WebUtility.HtmlEncode(original.Subject)}</p>{body}";
                    model.Mode = "forward";

                    // İletilen mesajın ekleri yeni mesaja da eklenir
                    model.ExistingAttachments = original.Attachments;
                    model.KeepAttachmentIds = original.Attachments.Select(a => a.MessageAttachmentId).ToList();
                }
                model.CategoryId = original.CategoryId;
            }

            await FillComposeViewDataAsync(user, model);
            return View(model);
        }

        // command = "send" → gönder, "draft" → taslak olarak kaydet
        [HttpPost]
        [RequestSizeLimit(30 * 1024 * 1024)]
        public async Task<IActionResult> Compose(ComposeViewModel model, string? command)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;

            // Editörden gelen HTML her zaman temizlenir (XSS koruması)
            model.MessageDetail = ContentSanitizer.Sanitize(model.MessageDetail);
            model.Subject = model.Subject?.Trim();
            ModelState.Clear();

            // Düzenlenen taslak gerçekten bu kullanıcıya mı ait?
            Message? draft = null;
            if (model.DraftId.HasValue)
            {
                draft = await _messageService.Drafts(email).Include(m => m.Attachments).FirstOrDefaultAsync(m => m.MessageId == model.DraftId);
                if (draft == null)
                    return StatusCode(StatusCodes.Status403Forbidden);
            }

            // ---- Alıcılar (Kime / CC / BCC) ----
            var to = MailHelper.ParseEmails(model.ToEmails);
            var cc = MailHelper.ParseEmails(model.CcEmails).Where(e => !to.Contains(e, StringComparer.OrdinalIgnoreCase)).ToList();
            var bcc = MailHelper.ParseEmails(model.BccEmails).Where(e => !to.Concat(cc).Contains(e, StringComparer.OrdinalIgnoreCase)).ToList();
            var emailCheck = new EmailAddressAttribute();
            void CheckList(List<string> list, string key)
            {
                var bad = list.Where(e => !emailCheck.IsValid(e) || e.Length > 256).ToList();
                if (bad.Any()) ModelState.AddModelError(key, $"Geçersiz e-posta adresi: {string.Join(", ", bad)}");
            }
            CheckList(to, nameof(model.ToEmails));
            CheckList(cc, nameof(model.CcEmails));
            CheckList(bcc, nameof(model.BccEmails));
            if (to.Count + cc.Count + bcc.Count > MaxRecipients)
                ModelState.AddModelError(nameof(model.ToEmails), $"En fazla {MaxRecipients} alıcıya gönderebilirsiniz.");

            model.ToEmails = MailHelper.JoinEmails(to);
            model.CcEmails = MailHelper.JoinEmails(cc);
            model.BccEmails = MailHelper.JoinEmails(bcc);

            if (model.CategoryId.HasValue && !await _context.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
                ModelState.AddModelError(nameof(model.CategoryId), "Geçerli bir kategori seçin.");
            if (model.Subject?.Length > 200)
                ModelState.AddModelError(nameof(model.Subject), "Konu en fazla 200 karakter olabilir.");

            // ---- Ekler: korunacak mevcut ekler (kullanıcının görebildiği mesajlardan) + yeni dosyalar ----
            var keepIds = model.KeepAttachmentIds ?? new List<int>();
            var keep = (await _context.MessageAttachments.Include(a => a.Message)
                                 .Where(a => keepIds.Contains(a.MessageAttachmentId)).ToListAsync())
                       .Where(a => CanSee(a.Message, email)).ToList();
            model.ExistingAttachments = keep;
            model.KeepAttachmentIds = keep.Select(a => a.MessageAttachmentId).ToList();

            var files = (model.Files ?? new List<IFormFile>()).Where(f => f.Length > 0 || !string.IsNullOrEmpty(f.FileName)).ToList();
            var fileError = _attachmentService.Validate(files, keep.Sum(a => a.Size), keep.Count);
            if (fileError != null)
                ModelState.AddModelError(nameof(model.Files), fileError);

            // ================= Taslak olarak kaydet =================
            if (command == "draft")
            {
                if (!ModelState.IsValid)
                    return await ComposeErrorAsync(user, model);

                draft ??= new Message { SenderEmail = email, IsDraft = true };
                draft.ToList = model.ToEmails;
                draft.CcList = model.CcEmails;
                draft.BccList = model.BccEmails;
                draft.ReceiverEmail = null;
                draft.Subject = model.Subject;
                draft.MessageDetail = model.MessageDetail;
                draft.CategoryId = model.CategoryId;
                draft.SendDate = DateTime.Now;

                // Kaldırılan ekler silinir, başka mesajdan gelen ekler (iletme) kopyalanır, yeni dosyalar eklenir
                var removed = draft.Attachments.Where(a => !keep.Any(k => k.MessageAttachmentId == a.MessageAttachmentId)).ToList();
                foreach (var a in removed) draft.Attachments.Remove(a);
                _context.MessageAttachments.RemoveRange(removed);
                foreach (var k in keep.Where(k => k.MessageId != draft.MessageId || draft.MessageId == 0))
                    draft.Attachments.Add(AttachmentService.Copy(k));
                draft.Attachments.AddRange(await _attachmentService.SaveAsync(files));

                if (draft.MessageId == 0) _context.Messages.Add(draft);
                await _context.SaveChangesAsync();
                await _attachmentService.CleanupAsync(removed.Select(a => a.StoredName));

                Toast("Taslak kaydedildi.", "bi-floppy");
                return RedirectToAction(nameof(Drafts));
            }

            // ================= Gönder =================
            if (to.Count == 0)
                ModelState.AddModelError(nameof(model.ToEmails), "En az bir alıcı e-posta adresi girin.");
            if (string.IsNullOrEmpty(model.Subject))
                ModelState.AddModelError(nameof(model.Subject), "Konu alanı boş bırakılamaz.");
            if (string.IsNullOrWhiteSpace(MailHelper.PlainText(model.MessageDetail)))
                ModelState.AddModelError(nameof(model.MessageDetail), "Mesaj içeriği boş olamaz.");
            if (!model.CategoryId.HasValue)
                ModelState.AddModelError(nameof(model.CategoryId), "Bir kategori seçin.");

            if (!ModelState.IsValid)
                return await ComposeErrorAsync(user, model);

            var newAttachments = await _attachmentService.SaveAsync(files);
            var allAttachments = keep.Concat(newAttachments).ToList();

            // Uygulamaya kayıtlı alıcılar mesajı Gelen Kutusu'nda görür.
            // Kayıtlı olmayan adreslere (veya kullanıcı isterse herkese) SMTP ile gerçek e-posta gönderilir.
            var registered = await _messageService.RegisteredEmailsAsync(to.Concat(cc).Concat(bcc));
            bool ViaSmtp(string e) => model.SendAsEmail || !registered.Contains(e);
            var smtpTo = to.Where(ViaSmtp).ToList();
            var smtpCc = cc.Where(ViaSmtp).ToList();
            var smtpBcc = bcc.Where(ViaSmtp).ToList();
            var smtpCount = smtpTo.Count + smtpCc.Count + smtpBcc.Count;

            if (smtpCount > 0)
            {
                try
                {
                    await _mailService.SendMessageAsync(MailHelper.FullName(user), email, smtpTo, smtpCc, smtpBcc,
                        model.Subject!, model.MessageDetail!, MailHelper.PlainText(model.MessageDetail),
                        allAttachments.Select(a => (_attachmentService.PathOf(a.StoredName), a.FileName, a.ContentType)));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SMTP gönderimi başarısız");
                    await _attachmentService.CleanupAsync(newAttachments.Select(a => a.StoredName));
                    ModelState.AddModelError("", "E-posta gönderilemedi: alıcı adreslerini kontrol edin veya biraz sonra tekrar deneyin. Mesajı taslak olarak kaydedebilirsiniz.");
                    return await ComposeErrorAsync(user, model);
                }
            }

            // Her alıcı için ayrı kopya. İlk kopya gönderenin Gönderilenler'inde görünen ana kopyadır.
            var recipients = to.Select(e => (Email: e, Type: RecipientType.To))
                .Concat(cc.Select(e => (Email: e, Type: RecipientType.Cc)))
                .Concat(bcc.Select(e => (Email: e, Type: RecipientType.Bcc)))
                .ToList();

            var removedDraftFiles = new List<string>();
            if (draft != null)
            {
                removedDraftFiles = draft.Attachments.Select(a => a.StoredName).ToList();
                _context.MessageAttachments.RemoveRange(draft.Attachments);
                draft.Attachments = new List<MessageAttachment>();
            }

            var now = DateTime.Now;
            for (var i = 0; i < recipients.Count; i++)
            {
                var row = i == 0 && draft != null ? draft : new Message();
                row.SenderEmail = email;
                row.ReceiverEmail = recipients[i].Email;
                row.RecipientType = recipients[i].Type;
                row.ToList = model.ToEmails;
                row.CcList = model.CcEmails;
                row.BccList = model.BccEmails;
                row.Subject = model.Subject;
                row.MessageDetail = model.MessageDetail;
                row.CategoryId = model.CategoryId;
                row.SendDate = now;
                row.IsDraft = false;
                row.IsRead = false;
                row.IsStarredByReceiver = false;
                row.ReceiverStatus = MessageStatus.Active;
                row.SenderStatus = i == 0 ? MessageStatus.Active : MessageStatus.Deleted;
                row.Attachments.AddRange(allAttachments.Select(AttachmentService.Copy));
                if (row.MessageId == 0) _context.Messages.Add(row);
            }
            await _context.SaveChangesAsync();
            await _attachmentService.CleanupAsync(removedDraftFiles);

            var inApp = recipients.Count(r => registered.Contains(r.Email));
            Toast(smtpCount == 0
                    ? $"Mesaj {recipients.Count} alıcıya gönderildi."
                    : inApp == 0
                        ? $"Mesaj {smtpCount} adrese e-posta olarak gönderildi."
                        : $"Mesaj gönderildi: {inApp} Mailora kullanıcısı, {smtpCount} e-posta.",
                  "bi-send-check");
            return RedirectToAction(nameof(Sent));
        }

        // ================================================================
        // MESAJ İŞLEMLERİ (yıldız, okundu, arşiv, çöp, geri al, kalıcı sil)
        // ================================================================

        // fetch() ile çağrılır → JSON döner
        [HttpPost]
        public async Task<IActionResult> ToggleStar(int id, string? folder)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;

            var message = await _messageService.FindForUserAsync(id, email);
            var side = message == null ? null : MessageService.ResolveSide(message, email, Folders.Normalize(folder));
            if (message == null || side == null || message.IsDraft)
                return Json(new { success = false, message = "Mesaj bulunamadı." });

            bool starred;
            if (side == MessageSide.Receiver) starred = message.IsStarredByReceiver = !message.IsStarredByReceiver;
            else starred = message.IsStarredBySender = !message.IsStarredBySender;
            await _context.SaveChangesAsync();

            return Json(new { success = true, starred, starredCount = await _messageService.Starred(email).CountAsync() });
        }

        // Liste ve detay sayfasındaki tüm toplu işlemler
        // command: read | unread | archive | unarchive | trash | restore | delete | empty
        [HttpPost]
        public async Task<IActionResult> Bulk(int[]? ids, string? command, string? folder, string? returnUrl)
        {
            var user = await CurrentUserAsync();
            var email = user.Email!;
            folder = Folders.Normalize(folder);

            List<Message> messages = command == "empty"
                ? await _messageService.Trash(email).Include(m => m.Attachments).ToListAsync()
                : await _messageService.LoadOwnedAsync(ids ?? Array.Empty<int>(), email);

            int affected = 0;
            var removedFiles = new List<string>();
            foreach (var m in messages)
            {
                var side = MessageService.ResolveSide(m, email, folder);
                if (side == null) continue;
                var status = MessageService.StatusOf(m, side.Value);
                void SetStatus(MessageStatus s) { if (side == MessageSide.Receiver) m.ReceiverStatus = s; else m.SenderStatus = s; }

                switch (command)
                {
                    case "read" when side == MessageSide.Receiver:
                        m.IsRead = true; affected++; break;
                    case "unread" when side == MessageSide.Receiver:
                        m.IsRead = false; affected++; break;
                    case "archive" when status == MessageStatus.Active && !m.IsDraft:
                        SetStatus(MessageStatus.Archived); affected++; break;
                    case "unarchive" when status == MessageStatus.Archived:
                        SetStatus(MessageStatus.Active); affected++; break;
                    case "trash" when status is MessageStatus.Active or MessageStatus.Archived:
                        SetStatus(MessageStatus.Trash); affected++; break;
                    case "restore" when status == MessageStatus.Trash:
                        SetStatus(MessageStatus.Active); affected++; break;
                    case "delete" or "empty" when status == MessageStatus.Trash:
                        if (_messageService.DeletePermanently(m, side.Value))
                            removedFiles.AddRange(m.Attachments.Select(a => a.StoredName));
                        affected++; break;
                }
            }
            await _context.SaveChangesAsync();
            await _attachmentService.CleanupAsync(removedFiles);

            var one = affected == 1;
            var text = command switch
            {
                "read" => $"{affected} mesaj okundu olarak işaretlendi.",
                "unread" => $"{affected} mesaj okunmadı olarak işaretlendi.",
                "archive" => one ? "Mesaj arşivlendi." : $"{affected} mesaj arşivlendi.",
                "unarchive" => one ? "Mesaj gelen kutusuna taşındı." : $"{affected} mesaj arşivden çıkarıldı.",
                "trash" => one ? "Mesaj çöp kutusuna taşındı." : $"{affected} mesaj çöp kutusuna taşındı.",
                "restore" => one ? "Mesaj geri alındı." : $"{affected} mesaj geri alındı.",
                "delete" => one ? "Mesaj kalıcı olarak silindi." : $"{affected} mesaj kalıcı olarak silindi.",
                "empty" => "Çöp kutusu boşaltıldı.",
                _ => "İşlem tamamlandı."
            };
            Toast(affected > 0 || command == "empty" ? text : "Seçili mesajlarda yapılacak işlem yok.",
                  command switch
                  {
                      "trash" or "delete" or "empty" => "bi-trash3",
                      "restore" => "bi-arrow-counterclockwise",
                      "archive" or "unarchive" => "bi-archive",
                      _ => "bi-check2-circle"
                  });

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);
            return RedirectToAction(FolderAction(folder));
        }

        // Yeni mesaj bildirimi: sayfa açıkken düzenli aralıklarla çağrılır (mailora.js)
        [HttpGet]
        public async Task<IActionResult> UnreadStatus()
        {
            var user = await CurrentUserAsync();
            var inbox = _messageService.Inbox(user.Email!);
            var latest = await inbox.OrderByDescending(m => m.MessageId)
                                    .Select(m => new { m.MessageId, m.SenderEmail, m.Subject, m.IsRead })
                                    .FirstOrDefaultAsync();

            return Json(new
            {
                unread = await inbox.CountAsync(m => !m.IsRead),
                latestId = latest?.MessageId ?? 0,
                latestFrom = latest?.SenderEmail,
                latestSubject = latest?.Subject,
                latestUnread = latest != null && !latest.IsRead,
                latestUrl = latest == null ? null : Url.Action(nameof(Detail), new { id = latest.MessageId, folder = Folders.Inbox })
            });
        }

        // ================================================================
        // YARDIMCILAR
        // ================================================================

        private async Task<AppUser> CurrentUserAsync()
        {
            // [Authorize] sayesinde kullanıcı her zaman vardır
            return (await _userManager.GetUserAsync(User))!;
        }

        // Kullanıcı bu mesaj kopyasını görebilir mi? (ek indirme / iletme için)
        private static bool CanSee(Message m, string email) =>
            (string.Equals(m.SenderEmail, email, StringComparison.OrdinalIgnoreCase) && m.SenderStatus != MessageStatus.Deleted) ||
            (string.Equals(m.ReceiverEmail, email, StringComparison.OrdinalIgnoreCase) && !m.IsDraft && m.ReceiverStatus != MessageStatus.Deleted);

        private static string FolderAction(string folder) => folder switch
        {
            Folders.Sent => nameof(Sent),
            Folders.Drafts => nameof(Drafts),
            Folders.Starred => nameof(Starred),
            Folders.Archive => nameof(Archive),
            Folders.Trash => nameof(Trash),
            _ => nameof(Inbox)
        };

        private static string FolderTitle(string folder) => folder switch
        {
            Folders.Sent => "Gönderilenler",
            Folders.Drafts => "Taslaklar",
            Folders.Starred => "Yıldızlı Mesajlar",
            Folders.Archive => "Arşiv",
            Folders.Trash => "Çöp Kutusu",
            _ => "Gelen Kutusu"
        };

        private void Toast(string text, string icon = "bi-check2-circle")
        {
            TempData["Toast"] = text;
            TempData["ToastIcon"] = icon;
        }

        private async Task<List<MessageRowViewModel>> BuildRowsAsync(List<Message> messages, string email, string folder)
        {
            var emails = messages.SelectMany(m => MailHelper.ParseEmails(m.ToList ?? m.ReceiverEmail).Take(1).Append(m.SenderEmail));
            var people = await _messageService.UsersByEmailAsync(emails);

            return messages.Select(m =>
            {
                var side = MessageService.ResolveSide(m, email, folder) ?? MessageSide.Sender;

                // Gelen mesajda gönderen; gönderilen / taslakta alıcılar ("Ayşe +2")
                string counterpart;
                var extra = 0;
                if (side == MessageSide.Receiver)
                    counterpart = m.SenderEmail;
                else
                {
                    var all = MailHelper.ParseEmails(m.ToList ?? m.ReceiverEmail)
                        .Concat(MailHelper.ParseEmails(m.CcList)).Concat(MailHelper.ParseEmails(m.BccList)).ToList();
                    counterpart = all.FirstOrDefault() ?? "";
                    extra = Math.Max(0, all.Count - 1);
                }
                people.TryGetValue(counterpart, out var person);
                var name = person != null ? MailHelper.FullName(person) : (counterpart == "" ? "(Alıcı yok)" : counterpart);

                return new MessageRowViewModel
                {
                    Message = m,
                    Side = side,
                    CounterpartEmail = counterpart,
                    CounterpartName = extra > 0 ? $"{name} +{extra}" : name,
                    CounterpartImage = person?.ImageUrl,
                    Unread = side == MessageSide.Receiver && !m.IsRead,
                    Starred = MessageService.IsStarred(m, side),
                    Snippet = MailHelper.Snippet(m.MessageDetail),
                    AttachmentCount = m.Attachments.Count,
                    Url = m.IsDraft
                        ? Url.Action(nameof(Compose), new { draftId = m.MessageId }) ?? ""
                        : Url.Action(nameof(Detail), new { id = m.MessageId, folder }) ?? ""
                };
            }).ToList();
        }

        private async Task FillComposeViewDataAsync(AppUser user, ComposeViewModel model)
        {
            var email = user.Email!;
            ViewBag.Categories = new SelectList(await _context.Categories.OrderBy(c => c.CategoryName).ToListAsync(),
                                                "CategoryId", "CategoryName", model.CategoryId);

            // Otomatik tamamlama: yalnızca kullanıcının daha önce yazıştığı adresler
            ViewBag.Contacts = await _context.Messages
                .Where(m => (m.SenderEmail == email && m.ReceiverEmail != null) || m.ReceiverEmail == email)
                .Select(m => m.SenderEmail == email ? m.ReceiverEmail! : m.SenderEmail)
                .Distinct().Take(50).ToListAsync();

            ViewBag.User = user;
            ViewData["Title"] = model.Mode switch
            {
                "draft" => "Taslağı Düzenle",
                "reply" => "Yanıtla",
                "replyAll" => "Tümünü Yanıtla",
                "forward" => "İlet",
                _ => "Yeni Mesaj"
            };
            ViewData["ActiveMenu"] = model.Mode == "draft" ? Folders.Drafts : "compose";
        }

        private async Task<IActionResult> ComposeErrorAsync(AppUser user, ComposeViewModel model)
        {
            await FillComposeViewDataAsync(user, model);
            return View(nameof(Compose), model);
        }
    }
}
