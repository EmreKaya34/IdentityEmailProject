namespace MYAcedemy_IdentitiyEmailProject.Services
{
    // appsettings.json → "MailSettings" bölümü.
    // Gerçek adres ve uygulama şifresi koda / appsettings'e YAZILMAZ;
    // geliştirmede User Secrets ile verilir (README → Kurulum).
    public class MailSettings
    {
        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public string SenderName { get; set; } = "Mailora Yönetim Paneli";
        public string SenderAddress { get; set; } = "";
        public string AppPassword { get; set; } = "";
    }
}
