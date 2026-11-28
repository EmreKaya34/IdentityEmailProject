using Microsoft.EntityFrameworkCore;
using MYAcedemy_IdentitiyEmailProject.Context;
using MYAcedemy_IdentitiyEmailProject.Entites;

namespace MYAcedemy_IdentitiyEmailProject.Services
{
    // Mesaj eklerinin diskte saklanması.
    // Dosyalar wwwroot DIŞINDA (App_Data/attachments) tutulur; doğrudan URL ile açılamaz,
    // yalnızca MessageController.Attachment yetki kontrolünden sonra indirir.
    public class AttachmentService
    {
        public const long MaxFileSize = 10 * 1024 * 1024;   // dosya başına 10 MB
        public const long MaxTotalSize = 25 * 1024 * 1024;  // mesaj başına toplam 25 MB
        public const int MaxFileCount = 10;

        // Çalıştırılabilir / betik dosyaları kabul edilmez
        private static readonly string[] BlockedExtensions =
        {
            ".exe", ".bat", ".cmd", ".com", ".msi", ".dll", ".scr", ".ps1", ".vbs", ".js", ".jse", ".wsf", ".hta", ".cpl", ".jar", ".sh"
        };

        private readonly EmailContext _context;
        private readonly string _folder;

        public AttachmentService(EmailContext context, IWebHostEnvironment env)
        {
            _context = context;
            _folder = Path.Combine(env.ContentRootPath, "App_Data", "attachments");
        }

        public string PathOf(string storedName) => Path.Combine(_folder, Path.GetFileName(storedName));

        // Yükleme öncesi kontrol: boyut, adet ve dosya türü
        public string? Validate(IReadOnlyCollection<IFormFile> files, long existingTotal, int existingCount)
        {
            if (files.Count + existingCount > MaxFileCount)
                return $"En fazla {MaxFileCount} dosya ekleyebilirsiniz.";

            foreach (var f in files)
            {
                if (f.Length == 0) return $"\"{f.FileName}\" dosyası boş.";
                if (f.Length > MaxFileSize) return $"\"{f.FileName}\" 10 MB sınırını aşıyor.";
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                if (BlockedExtensions.Contains(ext)) return $"\"{f.FileName}\" güvenlik nedeniyle eklenemez ({ext}).";
            }

            if (files.Sum(f => f.Length) + existingTotal > MaxTotalSize)
                return "Eklerin toplam boyutu 25 MB'ı aşamaz.";

            return null;
        }

        // Dosyaları diske kaydeder ve henüz bir mesaja bağlanmamış ek kayıtları döndürür
        public async Task<List<MessageAttachment>> SaveAsync(IEnumerable<IFormFile> files)
        {
            Directory.CreateDirectory(_folder);
            var result = new List<MessageAttachment>();

            foreach (var f in files)
            {
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                var stored = $"{Guid.NewGuid():N}{ext}";
                await using (var stream = File.Create(PathOf(stored)))
                {
                    await f.CopyToAsync(stream);
                }

                result.Add(new MessageAttachment
                {
                    FileName = Path.GetFileName(f.FileName),
                    StoredName = stored,
                    ContentType = string.IsNullOrEmpty(f.ContentType) ? "application/octet-stream" : f.ContentType,
                    Size = f.Length
                });
            }
            return result;
        }

        // Aynı dosyayı gösteren yeni bir ek kaydı (başka bir mesaj kopyası için)
        public static MessageAttachment Copy(MessageAttachment a) => new()
        {
            FileName = a.FileName,
            StoredName = a.StoredName,
            ContentType = a.ContentType,
            Size = a.Size
        };

        // Artık hiçbir mesajın kullanmadığı dosyaları diskten siler (SaveChanges'tan sonra çağrılır)
        public async Task CleanupAsync(IEnumerable<string> storedNames)
        {
            foreach (var name in storedNames.Distinct())
            {
                if (await _context.MessageAttachments.AnyAsync(a => a.StoredName == name)) continue;
                var path = PathOf(name);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        public static string FormatSize(long bytes) =>
            bytes < 1024 ? $"{bytes} B" :
            bytes < 1024 * 1024 ? $"{bytes / 1024.0:0} KB" :
            $"{bytes / (1024.0 * 1024):0.#} MB";

        // Dosya türüne göre ikon ve renk (tema: .att .fi)
        public static (string Icon, string Color) IconOf(string fileName)
        {
            var ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext switch
            {
                ".pdf" => ("bi-file-earmark-pdf-fill", "av-rose"),
                ".doc" or ".docx" or ".odt" or ".rtf" => ("bi-file-earmark-word-fill", "av-blue"),
                ".xls" or ".xlsx" or ".csv" or ".ods" => ("bi-file-earmark-excel-fill", "av-mint"),
                ".ppt" or ".pptx" or ".odp" => ("bi-file-earmark-ppt-fill", "av-peach"),
                ".png" or ".jpg" or ".jpeg" or ".gif" or ".webp" or ".svg" or ".bmp" => ("bi-file-earmark-image-fill", "av-lav"),
                ".zip" or ".rar" or ".7z" or ".tar" or ".gz" => ("bi-file-earmark-zip-fill", "av-sun"),
                ".txt" or ".md" => ("bi-file-earmark-text-fill", "av-blue"),
                _ => ("bi-file-earmark-fill", "av-lav")
            };
        }
    }
}
