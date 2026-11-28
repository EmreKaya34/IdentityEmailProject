using System.ComponentModel.DataAnnotations;
using MYAcedemy_IdentitiyEmailProject.Entites;
using MYAcedemy_IdentitiyEmailProject.Services;

namespace MYAcedemy_IdentitiyEmailProject.Models
{
    // Gelen Kutusu, Gönderilenler, Taslaklar, Yıldızlılar ve Çöp Kutusu ortak liste sayfası
    public class MessageListViewModel
    {
        public string Folder { get; set; } = Folders.Inbox;
        public string Title { get; set; } = "";
        public string Icon { get; set; } = "bi-inbox";
        public string EmptyText { get; set; } = "";

        public List<MessageRowViewModel> Rows { get; set; } = new();
        public List<Category> Categories { get; set; } = new();

        public int FolderCount { get; set; }   // klasördeki toplam mesaj
        public int FilteredCount { get; set; } // arama / filtre sonrası
        public int UnreadCount { get; set; }

        // Arama ve filtreler (GET parametreleri)
        public string? Query { get; set; }
        public int? CategoryId { get; set; }
        public string Sort { get; set; } = "new";     // new | old
        public string Filter { get; set; } = "all";   // all | unread | starred | attach

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int PageCount => Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));

        public string UserEmail { get; set; } = "";
        public bool HasFilters => !string.IsNullOrWhiteSpace(Query) || CategoryId.HasValue || Filter != "all";
    }

    public class MessageRowViewModel
    {
        public Message Message { get; set; } = null!;
        public MessageSide Side { get; set; }
        public string CounterpartEmail { get; set; } = "";
        public string CounterpartName { get; set; } = "";
        public string? CounterpartImage { get; set; }
        public bool Unread { get; set; }
        public bool Starred { get; set; }
        public string Snippet { get; set; } = "";
        public string Url { get; set; } = "";
        public int AttachmentCount { get; set; }
    }

    public class MessageDetailViewModel
    {
        public Message Message { get; set; } = null!;
        public MessageSide Side { get; set; }
        public string Folder { get; set; } = Folders.Inbox;
        public bool Starred { get; set; }
        public MessageStatus Status { get; set; }

        public string SenderName { get; set; } = "";
        public string? SenderImage { get; set; }

        // Alıcı listeleri (BCC yalnızca gönderene gösterilir)
        public List<RecipientView> To { get; set; } = new();
        public List<RecipientView> Cc { get; set; } = new();
        public List<RecipientView> Bcc { get; set; } = new();
        public bool CanReplyAll { get; set; }

        // Yan karttaki karşı taraf
        public string OtherName { get; set; } = "";
        public string OtherEmail { get; set; } = "";
        public string? OtherImage { get; set; }
        public bool OtherIsRegistered { get; set; }

        public string BackUrl { get; set; } = "";
        public string BackTitle { get; set; } = "";
    }

    public record RecipientView(string Email, string Name, bool IsRegistered);

    public class ComposeViewModel
    {
        public int? DraftId { get; set; }

        // Virgülle ayrılmış adres listeleri
        [Display(Name = "Kime")]
        public string? ToEmails { get; set; }

        [Display(Name = "CC")]
        public string? CcEmails { get; set; }

        [Display(Name = "BCC")]
        public string? BccEmails { get; set; }

        // Yeni yüklenen dosyalar
        public List<IFormFile>? Files { get; set; }

        // Mesaja dahil edilecek mevcut ekler (taslağın ekleri veya iletilen mesajın ekleri)
        public List<int>? KeepAttachmentIds { get; set; }

        // Ekranda listelenen mevcut ekler (yalnızca gösterim)
        public List<MessageAttachment> ExistingAttachments { get; set; } = new();

        [Display(Name = "Konu")]
        public string? Subject { get; set; }

        [Display(Name = "Mesaj")]
        public string? MessageDetail { get; set; }

        [Display(Name = "Kategori")]
        public int? CategoryId { get; set; }

        // Uygulamaya kayıtlı bir kullanıcıya yazılsa bile gerçek e-posta olarak da gönder
        public bool SendAsEmail { get; set; }

        // Sayfa başlığı için: new | draft | reply | forward
        public string Mode { get; set; } = "new";
    }
}
