namespace MYAcedemy_IdentitiyEmailProject.Entites
{
    // Mesaj eki. Dosyanın kendisi App_Data/attachments klasöründe rastgele bir adla saklanır
    // (wwwroot dışında olduğu için yalnızca yetkili kullanıcı Message/Attachment üzerinden indirebilir).
    // Birden fazla alıcıya giden mesajda her kopyanın kendi ek kaydı vardır ama hepsi aynı dosyayı gösterir.
    public class MessageAttachment
    {
        public int MessageAttachmentId { get; set; }

        public int MessageId { get; set; }
        public Message Message { get; set; } = null!;

        public string FileName { get; set; } = "";      // kullanıcının yüklediği orijinal ad
        public string StoredName { get; set; } = "";    // diskteki rastgele ad
        public string ContentType { get; set; } = "application/octet-stream";
        public long Size { get; set; }
    }
}
