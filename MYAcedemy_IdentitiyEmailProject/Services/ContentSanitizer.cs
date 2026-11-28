using Ganss.Xss;

namespace MYAcedemy_IdentitiyEmailProject.Services
{
    // Zengin metin editöründen gelen HTML'i temizler.
    // <script>, onclick=..., javascript: bağlantıları gibi zararlı içerikler kaldırılır (XSS koruması);
    // kalın, italik, liste, başlık, alıntı, renk ve bağlantı gibi biçimler korunur.
    public static class ContentSanitizer
    {
        private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

        private static HtmlSanitizer CreateSanitizer()
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            foreach (var tag in new[] { "p", "div", "br", "span", "b", "strong", "i", "em", "u", "s", "strike",
                                        "ul", "ol", "li", "h1", "h2", "h3", "blockquote", "a", "font", "hr" })
                sanitizer.AllowedTags.Add(tag);

            sanitizer.AllowedAttributes.Clear();
            foreach (var attr in new[] { "href", "style", "color", "title" })
                sanitizer.AllowedAttributes.Add(attr);

            sanitizer.AllowedCssProperties.Clear();
            foreach (var prop in new[] { "color", "text-align", "font-weight", "font-style", "text-decoration" })
                sanitizer.AllowedCssProperties.Add(prop);

            sanitizer.AllowedSchemes.Clear();
            foreach (var scheme in new[] { "http", "https", "mailto" })
                sanitizer.AllowedSchemes.Add(scheme);

            // Bağlantılar yeni sekmede ve güvenli açılsın
            sanitizer.PostProcessNode += (_, e) =>
            {
                if (e.Node is AngleSharp.Html.Dom.IHtmlAnchorElement a)
                {
                    a.SetAttribute("target", "_blank");
                    a.SetAttribute("rel", "noopener noreferrer");
                }
            };
            sanitizer.AllowedAttributes.Add("target");
            sanitizer.AllowedAttributes.Add("rel");

            return sanitizer;
        }

        public static string Sanitize(string? html)
        {
            if (string.IsNullOrWhiteSpace(html)) return "";
            return Sanitizer.Sanitize(html).Trim();
        }
    }
}
