namespace MYAcedemy_IdentitiyEmailProject.Entites
{
    // Bir satır = bir alıcının kopyası.
    // Birden fazla alıcıya (Kime / CC / BCC) gönderilen mesajda her alıcı için ayrı satır oluşturulur;
    // böylece her alıcının okundu / yıldız / arşiv / çöp durumu birbirinden bağımsız olur.
    // Gönderen bu kopyalardan yalnızca birincisini (ana kopya) Gönderilenler'de görür;
    // diğer kopyalarda gönderen durumu "Deleted" olarak işaretlenir.
    public class Message
    {
        public int MessageId { get; set; }

        // Taslaklarda konu / içerik / alıcı boş olabilir
        public string? Subject { get; set; }
        public string? MessageDetail { get; set; }
        public string SenderEmail { get; set; } = "";

        // Bu kopyanın alıcısı (taslakta boştur)
        public string? ReceiverEmail { get; set; }
        public RecipientType RecipientType { get; set; }

        // Mesajın tüm alıcı listeleri (virgülle ayrılmış). Gösterim, "Tümünü yanıtla" ve taslaklar için.
        // BCC listesi yalnızca gönderene gösterilir.
        public string? ToList { get; set; }
        public string? CcList { get; set; }
        public string? BccList { get; set; }

        // Gönderilmiş mesajda gönderim tarihi, taslakta son kayıt tarihi
        public DateTime SendDate { get; set; }

        // true: henüz gönderilmemiş taslak (yalnızca gönderen görür)
        public bool IsDraft { get; set; }

        // ---- Alıcı tarafı ----
        public bool IsRead { get; set; }
        public bool IsStarredByReceiver { get; set; }
        public MessageStatus ReceiverStatus { get; set; }

        // ---- Gönderen tarafı ----
        public bool IsStarredBySender { get; set; }
        public MessageStatus SenderStatus { get; set; }

        public int? CategoryId { get; set; }
        public Category? Category { get; set; }

        public List<MessageAttachment> Attachments { get; set; } = new();
    }

    // Mesajın bir kullanıcı için durumu. Gönderen ve alıcı birbirinden bağımsızdır:
    // biri mesajı çöpe atsa da diğerinde görünmeye devam eder.
    public enum MessageStatus
    {
        Active = 0,   // Gelen Kutusu / Gönderilenler / Taslaklar
        Trash = 1,    // Çöp Kutusu (geri alınabilir)
        Deleted = 2,  // Kalıcı olarak silindi (hiçbir listede görünmez)
        Archived = 3  // Arşiv (gelen kutusundan kaldırılır, silinmez)
    }

    public enum RecipientType
    {
        To = 0,
        Cc = 1,
        Bcc = 2
    }
}
