using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;

namespace MYAcedemy_IdentitiyEmailProject.Services
{
    // Mesaj klasörleri. Adres çubuğunda ve formlarda küçük harfle kullanılır.
    public static class Folders
    {
        public const string Inbox = "inbox";
        public const string Sent = "sent";
        public const string Drafts = "drafts";
        public const string Starred = "starred";
        public const string Trash = "trash";
        public const string Archive = "archive";

        public static readonly string[] All = { Inbox, Sent, Drafts, Starred, Trash, Archive };

        public static string Normalize(string? folder) =>
            All.Contains(folder?.ToLowerInvariant()) ? folder!.ToLowerInvariant() : Inbox;
    }

    // Bir mesajın hangi tarafı üzerinde işlem yapılıyor
    public enum MessageSide { Sender, Receiver }

    // Tüm mesaj sorguları burada: her sorgu oturum açan kullanıcının e-posta adresiyle sınırlandırılır.
    // Böylece kimse URL / id değiştirerek başkasının mesajını göremez veya değiştiremez.
    public class MessageService
    {
        private readonly EmailContext _context;

        public MessageService(EmailContext context)
        {
            _context = context;
        }

        public IQueryable<Message> Inbox(string email) =>
            _context.Messages.Where(m => m.ReceiverEmail == email && !m.IsDraft && m.ReceiverStatus == MessageStatus.Active);

        public IQueryable<Message> Sent(string email) =>
            _context.Messages.Where(m => m.SenderEmail == email && !m.IsDraft && m.SenderStatus == MessageStatus.Active);

        public IQueryable<Message> Drafts(string email) =>
            _context.Messages.Where(m => m.SenderEmail == email && m.IsDraft && m.SenderStatus == MessageStatus.Active);

        public IQueryable<Message> Starred(string email) =>
            _context.Messages.Where(m =>
                (m.ReceiverEmail == email && !m.IsDraft && m.ReceiverStatus == MessageStatus.Active && m.IsStarredByReceiver) ||
                (m.SenderEmail == email && !m.IsDraft && m.SenderStatus == MessageStatus.Active && m.IsStarredBySender));

        public IQueryable<Message> Trash(string email) =>
            _context.Messages.Where(m =>
                (m.ReceiverEmail == email && !m.IsDraft && m.ReceiverStatus == MessageStatus.Trash) ||
                (m.SenderEmail == email && m.SenderStatus == MessageStatus.Trash));

        public IQueryable<Message> Archive(string email) =>
            _context.Messages.Where(m =>
                (m.ReceiverEmail == email && !m.IsDraft && m.ReceiverStatus == MessageStatus.Archived) ||
                (m.SenderEmail == email && !m.IsDraft && m.SenderStatus == MessageStatus.Archived));

        public IQueryable<Message> Folder(string folder, string email) => folder switch
        {
            Folders.Sent => Sent(email),
            Folders.Drafts => Drafts(email),
            Folders.Starred => Starred(email),
            Folders.Trash => Trash(email),
            Folders.Archive => Archive(email),
            _ => Inbox(email)
        };

        // Kullanıcının görebileceği tek bir mesaj (kalıcı silinmişler hariç). Başkasına aitse null döner.
        public Task<Message?> FindForUserAsync(int id, string email) =>
            _context.Messages.Include(m => m.Category).Include(m => m.Attachments).FirstOrDefaultAsync(m => m.MessageId == id &&
                ((m.SenderEmail == email && m.SenderStatus != MessageStatus.Deleted) ||
                 (m.ReceiverEmail == email && !m.IsDraft && m.ReceiverStatus != MessageStatus.Deleted)));

        // Mesaj var ama bu kullanıcıya ait değil mi? (403 / 404 ayrımı için)
        public Task<bool> ExistsAsync(int id) => _context.Messages.AnyAsync(m => m.MessageId == id);

        // Kullanıcının bu mesajdaki tarafı. Kendine gönderilen mesajda klasöre göre karar verilir.
        public static MessageSide? ResolveSide(Message m, string email, string? folder)
        {
            bool isReceiver = !m.IsDraft && string.Equals(m.ReceiverEmail, email, StringComparison.OrdinalIgnoreCase);
            bool isSender = string.Equals(m.SenderEmail, email, StringComparison.OrdinalIgnoreCase);

            if (isReceiver && isSender)
            {
                return folder switch
                {
                    Folders.Sent or Folders.Drafts => MessageSide.Sender,
                    Folders.Trash => m.ReceiverStatus == MessageStatus.Trash ? MessageSide.Receiver : MessageSide.Sender,
                    Folders.Archive => m.ReceiverStatus == MessageStatus.Archived ? MessageSide.Receiver : MessageSide.Sender,
                    Folders.Starred => m.ReceiverStatus == MessageStatus.Active && m.IsStarredByReceiver ? MessageSide.Receiver : MessageSide.Sender,
                    _ => m.ReceiverStatus != MessageStatus.Deleted ? MessageSide.Receiver : MessageSide.Sender
                };
            }
            if (isReceiver && m.ReceiverStatus != MessageStatus.Deleted) return MessageSide.Receiver;
            if (isSender && m.SenderStatus != MessageStatus.Deleted) return MessageSide.Sender;
            return null;
        }

        public static bool IsStarred(Message m, MessageSide side) =>
            side == MessageSide.Receiver ? m.IsStarredByReceiver : m.IsStarredBySender;

        public static MessageStatus StatusOf(Message m, MessageSide side) =>
            side == MessageSide.Receiver ? m.ReceiverStatus : m.SenderStatus;

        // Seçilen mesajları (yalnızca kullanıcının kendi mesajlarını) yükler
        public Task<List<Message>> LoadOwnedAsync(IEnumerable<int> ids, string email)
        {
            var idList = ids.Distinct().Take(500).ToList();
            return _context.Messages
                .Where(m => idList.Contains(m.MessageId) && (m.SenderEmail == email || (m.ReceiverEmail == email && !m.IsDraft)))
                .Include(m => m.Attachments)
                .ToListAsync();
        }

        // Kalıcı silme: iki taraf da sildiyse (veya taslaksa) satır veritabanından kaldırılır.
        // Satır kaldırıldıysa true döner (eklerin dosyaları da temizlenebilsin diye).
        public bool DeletePermanently(Message m, MessageSide side)
        {
            if (m.IsDraft)
            {
                _context.Messages.Remove(m);
                return true;
            }

            if (side == MessageSide.Receiver) m.ReceiverStatus = MessageStatus.Deleted;
            else m.SenderStatus = MessageStatus.Deleted;

            if (m.SenderStatus == MessageStatus.Deleted && m.ReceiverStatus == MessageStatus.Deleted)
            {
                _context.Messages.Remove(m);
                return true;
            }
            return false;
        }

        public async Task<FolderCounts> GetCountsAsync(string email) => new()
        {
            Inbox = await Inbox(email).CountAsync(),
            Unread = await Inbox(email).CountAsync(m => !m.IsRead),
            Sent = await Sent(email).CountAsync(),
            Drafts = await Drafts(email).CountAsync(),
            Starred = await Starred(email).CountAsync(),
            Trash = await Trash(email).CountAsync(),
            Archive = await Archive(email).CountAsync()
        };

        public Task SaveAsync() => _context.SaveChangesAsync();

        // E-posta adresi → kayıtlı kullanıcı (ad soyad ve fotoğrafı göstermek için)
        public async Task<Dictionary<string, AppUser>> UsersByEmailAsync(IEnumerable<string?> emails)
        {
            var list = emails.Where(e => !string.IsNullOrWhiteSpace(e))
                             .Select(e => e!.ToUpperInvariant()).Distinct().ToList();
            var result = new Dictionary<string, AppUser>(StringComparer.OrdinalIgnoreCase);
            if (list.Count == 0) return result;

            var users = await _context.Users.Where(u => u.NormalizedEmail != null && list.Contains(u.NormalizedEmail))
                                            .OrderByDescending(u => u.EmailConfirmed).ToListAsync();
            foreach (var u in users)
                if (u.Email != null && !result.ContainsKey(u.Email)) result[u.Email] = u;
            return result;
        }

        public Task<bool> IsRegisteredEmailAsync(string email)
        {
            var normalized = email.ToUpperInvariant();
            return _context.Users.AnyAsync(u => u.NormalizedEmail == normalized);
        }

        // Listedeki adreslerden uygulamaya kayıtlı olanlar
        public async Task<HashSet<string>> RegisteredEmailsAsync(IEnumerable<string> emails)
        {
            var normalized = emails.Select(e => e.ToUpperInvariant()).Distinct().ToList();
            var found = await _context.Users.Where(u => u.NormalizedEmail != null && normalized.Contains(u.NormalizedEmail))
                                            .Select(u => u.NormalizedEmail!).ToListAsync();
            return new HashSet<string>(found, StringComparer.OrdinalIgnoreCase);
        }
    }

    public class FolderCounts
    {
        public int Inbox { get; set; }
        public int Unread { get; set; }
        public int Sent { get; set; }
        public int Drafts { get; set; }
        public int Starred { get; set; }
        public int Trash { get; set; }
        public int Archive { get; set; }
    }
}
