using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using MYAcedemy_IdentitiyEmailProject.Entites;

namespace MYAcedemy_IdentitiyEmailProject.Helpers
{
    // View'larda kullanılan küçük biçimlendirme yardımcıları (avatar, tarih, özet, kategori rengi)
    public static class MailHelper
    {
        public static readonly CultureInfo Tr = new("tr-TR");

        private static readonly string[] AvatarColors = { "av-lav", "av-blue", "av-mint", "av-rose", "av-peach", "av-sun" };

        // Kategori renkleri: (CSS sınıfı, grafik rengi)
        private static readonly (string Css, string Hex)[] CategoryPalette =
        {
            ("tag-c0", "#8B7FD6"), ("tag-c1", "#5CC09A"), ("tag-c2", "#EBA27A"), ("tag-c3", "#6FA8E8"),
            ("tag-c4", "#E07597"), ("tag-c5", "#F2B84B"), ("tag-c6", "#4FB3B3"), ("tag-c7", "#9A9DB0")
        };

        public static string FullName(AppUser? user)
        {
            if (user == null) return "";
            var name = $"{user.Name} {user.Surname}".Trim();
            return string.IsNullOrEmpty(name) ? user.UserName ?? "" : name;
        }

        // "Ahmet Yılmaz" → "AY", "oguz@gmail.com" → "O"
        public static string Initials(string? name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "?";
            if (name.Contains('@')) name = name.Split('@')[0];
            var parts = name.Split(new[] { ' ', '.', '_', '-' }, StringSplitOptions.RemoveEmptyEntries);
            var letters = string.Concat(parts.Take(2).Select(p => p[0]));
            return (letters.Length > 0 ? letters : name[..1]).ToUpper(Tr);
        }

        // Aynı kişi her zaman aynı renkte görünür
        public static string AvatarColor(string? key)
        {
            var h = 0;
            foreach (var c in (key ?? "").ToLowerInvariant()) h = (h * 31 + c) & 0x7fffffff;
            return AvatarColors[h % AvatarColors.Length];
        }

        // HTML içerikten tek satırlık düz metin özet
        public static string Snippet(string? html, int max = 140)
        {
            var text = PlainText(html);
            return text.Length > max ? text[..max].TrimEnd() + "…" : text;
        }

        public static string PlainText(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";
            var text = Regex.Replace(html, "<(br|/p|/div|/li|/h[1-6])[^>]*>", " ", RegexOptions.IgnoreCase);
            text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", " "));
            return Regex.Replace(text, @"\s+", " ").Trim();
        }

        // Bugün → 10:42 · Dün → Dün · Bu yıl → 4 Kas · Eski → 12.03.2025
        public static string ShortTime(DateTime d)
        {
            var today = DateTime.Today;
            if (d.Date == today) return d.ToString("HH:mm", Tr);
            if (d.Date == today.AddDays(-1)) return "Dün";
            if (d.Year == today.Year) return d.ToString("d MMM", Tr);
            return d.ToString("dd.MM.yyyy", Tr);
        }

        public static string LongTime(DateTime d) => d.ToString("d MMMM yyyy, dddd HH:mm", Tr);

        public static string CategoryClass(int? categoryId) =>
            categoryId.HasValue ? CategoryPalette[Math.Abs(categoryId.Value) % CategoryPalette.Length].Css : "tag-c7";

        public static string CategoryColor(int? categoryId) =>
            categoryId.HasValue ? CategoryPalette[Math.Abs(categoryId.Value) % CategoryPalette.Length].Hex : "#9A9DB0";

        // ahmet.yilmaz@gmail.com → a***z@gmail.com
        public static string MaskEmail(string? email)
        {
            if (string.IsNullOrEmpty(email) || !email.Contains('@')) return email ?? "";
            var parts = email.Split('@', 2);
            var name = parts[0];
            if (name.Length == 0) return email;
            var visible = name.Length <= 2 ? name[..1] : name[0] + "***" + name[^1];
            return visible + "@" + parts[1];
        }

        // "a@x.com, b@y.com; c@z.com" → ayrı adresler (boşluklar ve tekrarlar temizlenir)
        public static List<string> ParseEmails(string? list) =>
            (list ?? "").Split(new[] { ',', ';', ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(e => e.Trim().Trim('<', '>'))
                        .Where(e => e.Length > 0)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();

        public static string? JoinEmails(IEnumerable<string> emails)
        {
            var joined = string.Join(", ", emails);
            return joined.Length == 0 ? null : joined;
        }

        // "Ynt: Ynt: Konu" gibi tekrarları önler
        public static string WithPrefix(string prefix, string? subject)
        {
            subject = (subject ?? "").Trim();
            return subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? subject : $"{prefix} {subject}".Trim();
        }
    }
}
