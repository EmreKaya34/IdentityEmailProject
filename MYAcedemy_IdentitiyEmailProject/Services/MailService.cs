using System.Net;
using MailKit;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace MYAcedemy_IdentitiyEmailProject.Services
{
    // SMTP (Gmail) üzerinden gerçek e-posta gönderimi:
    // doğrulama kodu, şifre sıfırlama bağlantısı ve uygulama dışındaki adreslere mesaj.
    // Gönderen adres ve uygulama şifresi yapılandırmadan (MailSettings) okunur.
    public class MailService
    {
        private readonly MailSettings _settings;

        public MailService(IOptions<MailSettings> settings)
        {
            _settings = settings.Value;
        }

        public static int CreateValidCode()
        {
            return Random.Shared.Next(100000, 1000000);
        }

        public async Task SendValidCodeAsync(string email, int validCode)
        {
            var bodyBuilder = new BodyBuilder();
            bodyBuilder.TextBody = "Doğrulama Kodunuz: " + validCode;
            bodyBuilder.HtmlBody = Layout("E-posta Doğrulama",
                "<p>Mailora hesabınızı doğrulamak için aşağıdaki 6 haneli kodu kullanın:</p>" +
                $"<p style=\"font-size:30px;font-weight:800;letter-spacing:6px;color:#7467C7;margin:18px 0\">{validCode}</p>" +
                "<p style=\"color:#85899B\">Bu işlemi siz yapmadıysanız bu e-postayı dikkate almayın.</p>");

            await SendAsync(email, "Email Doğrulama Kodu", bodyBuilder);
        }

        public async Task SendPasswordResetAsync(string email, string userName, string resetLink)
        {
            var safeLink = WebUtility.HtmlEncode(resetLink);
            var bodyBuilder = new BodyBuilder();
            bodyBuilder.TextBody = $"Merhaba {userName},\n\nŞifrenizi yenilemek için bu bağlantıyı açın (1 saat geçerli, tek kullanımlık):\n{resetLink}";
            bodyBuilder.HtmlBody = Layout("Şifre Yenileme",
                $"<p>Merhaba <b>{WebUtility.HtmlEncode(userName)}</b>,</p>" +
                "<p>Mailora hesabınız için şifre yenileme talebi aldık. Yeni şifrenizi belirlemek için aşağıdaki butona tıklayın.</p>" +
                $"<p style=\"margin:22px 0\"><a href=\"{safeLink}\" style=\"background:#8B7FD6;color:#fff;padding:12px 22px;border-radius:10px;text-decoration:none;font-weight:700\">Şifremi Yenile</a></p>" +
                "<p style=\"color:#85899B\">Bağlantı <b>1 saat</b> geçerlidir ve yalnızca bir kez kullanılabilir. Bu talebi siz yapmadıysanız şifreniz değişmez; e-postayı dikkate almayın.</p>");

            await SendAsync(email, "Mailora Şifre Yenileme", bodyBuilder);
        }

        // Uygulama içinden yazılan mesajı gerçek bir e-posta adresine gönderir.
        // Gmail SMTP yalnızca kendi hesabından gönderime izin verdiği için gönderen adres sabittir;
        // yanıtlar kullanıcının kendi adresine gitsin diye Reply-To ayarlanır.
        // to / cc / bcc listelerinden en az biri dolu olmalıdır. Ekler: (disk yolu, dosya adı, içerik türü)
        public async Task SendMessageAsync(string fromName, string fromEmail,
                                           IEnumerable<string> to, IEnumerable<string> cc, IEnumerable<string> bcc,
                                           string subject, string htmlBody, string textBody,
                                           IEnumerable<(string Path, string FileName, string ContentType)> attachments)
        {
            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = htmlBody + $"<hr><p style=\"color:#85899B;font-size:12px\">Bu mesaj Mailora üzerinden {WebUtility.HtmlEncode(fromName)} &lt;{WebUtility.HtmlEncode(fromEmail)}&gt; tarafından gönderildi.</p>",
                TextBody = textBody
            };

            foreach (var a in attachments)
            {
                await using var stream = File.OpenRead(a.Path);
                var part = await bodyBuilder.Attachments.AddAsync(a.FileName, stream, ContentType.Parse(a.ContentType));
            }

            await SendAsync(to, subject, bodyBuilder, $"{fromName} (Mailora)", fromEmail, cc, bcc);
        }

        private Task SendAsync(string toEmail, string subject, BodyBuilder bodyBuilder, string? fromName = null, string? replyTo = null) =>
            SendAsync(new[] { toEmail }, subject, bodyBuilder, fromName, replyTo, null, null);

        private async Task SendAsync(IEnumerable<string> to, string subject, BodyBuilder bodyBuilder, string? fromName, string? replyTo,
                                     IEnumerable<string>? cc, IEnumerable<string>? bcc)
        {
            if (string.IsNullOrWhiteSpace(_settings.SenderAddress) || string.IsNullOrWhiteSpace(_settings.AppPassword))
                throw new InvalidOperationException(
                    "SMTP ayarları eksik: MailSettings:SenderAddress ve MailSettings:AppPassword değerlerini User Secrets ile girin (README → Kurulum).");

            MimeMessage mimeMessage = new MimeMessage();

            mimeMessage.From.Add(new MailboxAddress(fromName ?? _settings.SenderName, _settings.SenderAddress));
            foreach (var e in to) mimeMessage.To.Add(MailboxAddress.Parse(e));
            foreach (var e in cc ?? Enumerable.Empty<string>()) mimeMessage.Cc.Add(MailboxAddress.Parse(e));
            foreach (var e in bcc ?? Enumerable.Empty<string>()) mimeMessage.Bcc.Add(MailboxAddress.Parse(e));
            if (!string.IsNullOrEmpty(replyTo))
                mimeMessage.ReplyTo.Add(MailboxAddress.Parse(replyTo));

            mimeMessage.Subject = subject;
            mimeMessage.Body = bodyBuilder.ToMessageBody();

            using SmtpClient client = new SmtpClient();
            await client.ConnectAsync(_settings.Host, _settings.Port, false);
            await client.AuthenticateAsync(_settings.SenderAddress, _settings.AppPassword);
            await client.SendAsync(mimeMessage);
            await client.DisconnectAsync(true);
        }

        private static string Layout(string title, string content) =>
            "<div style=\"font-family:Segoe UI,Arial,sans-serif;background:#F8F9FD;padding:28px\">" +
            "<div style=\"max-width:520px;margin:0 auto;background:#fff;border-radius:18px;padding:28px 30px;color:#303348\">" +
            "<div style=\"font-size:20px;font-weight:800;margin-bottom:6px\">Mail<span style=\"color:#8B7FD6\">ora</span></div>" +
            $"<h2 style=\"font-size:19px;margin:14px 0 10px\">{title}</h2>{content}</div></div>";
    }
}
