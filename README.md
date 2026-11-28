# 📧 Mailora – E-Posta ve Mesajlaşma Yönetim Sistemi

**ASP.NET Core MVC · Entity Framework Core · SQL Server · ASP.NET Core Identity**

Kullanıcıların hesap oluşturabildiği, e-posta adreslerini 6 haneli kodla doğrulayabildiği, birden fazla alıcıya (Kime / CC / BCC) ekli mesaj gönderip alabildiği ve e-posta kutularını yönetebildiği; kullanıcıya özel dinamik dashboard ve SMTP e-posta altyapısı içeren web tabanlı bir uygulama.

---

## 📸 Ekran Görüntüleri

### 🔐 Giriş & Kayıt Ekranları
<p>
  <img src="screenshots/01-giris.jpg" width="49%" alt="Giriş">
  <img src="screenshots/02-kayit.jpg" width="49%" alt="Kayıt Ol">
</p>
<img src="screenshots/03-sifremi-unuttum.jpg" width="49%" alt="Şifremi Unuttum">

### 📊 Kullanıcı Dashboard
<img src="screenshots/05-dashboard.jpg" width="100%" alt="Dashboard">
<img src="screenshots/06-dashboard-alt.jpg" width="100%" alt="Dashboard - Son mesajlar ve en sık yazışılanlar">

### 📥 Gelen Kutusu
<img src="screenshots/07-gelen-kutusu.jpg" width="100%" alt="Gelen Kutusu">

### 📤 Gönderilen Mesajlar
<img src="screenshots/08-gonderilenler.jpg" width="100%" alt="Gönderilenler">

### 📨 Mesaj Detayı & Mesaj Oluşturma
<p>
  <img src="screenshots/09-mesaj-detay.jpg" width="49%" alt="Mesaj Detayı (Kime / CC / BCC ve ekler)">
  <img src="screenshots/10-yeni-mesaj.jpg" width="49%" alt="Yeni Mesaj">
</p>

### ⭐ Yıldızlılar, Taslaklar, Arşiv & Çöp Kutusu
<p>
  <img src="screenshots/11-yildizlilar.jpg" width="49%" alt="Yıldızlı Mesajlar">
  <img src="screenshots/12-taslaklar.jpg" width="49%" alt="Taslaklar">
</p>
<p>
  <img src="screenshots/13-arsiv.jpg" width="49%" alt="Arşiv">
  <img src="screenshots/14-cop-kutusu.jpg" width="49%" alt="Çöp Kutusu">
</p>

### 👤 Profil Yönetimi
<img src="screenshots/15-profil.jpg" width="100%" alt="Profilim">

---

## 📖 Proje Hakkında

**Mailora**, M&Y Yazılım Akademi 12. Dönem Bootcamp'i kapsamında geliştirilen ASP.NET Core MVC tabanlı bir e-posta ve mesajlaşma yönetim uygulamasıdır.

Uygulama; kullanıcı kimlik doğrulama süreçlerini, e-posta gönderim işlemlerini ve mesaj yönetimini tek bir platformda bir araya getirir. Arayüz, verilen statik **Mailora** teması esas alınarak Razor görünümlerine dönüştürülmüş ve tüm ekranlar veritabanından beslenen dinamik sayfalar haline getirilmiştir.

Uygulama iki temel bölümden oluşur:

- **Kullanıcı Paneli:** Gelen, gönderilen, taslak, yıldızlı, arşiv ve çöp kutusu klasörleri; mesaj oluşturma, yanıtlama, iletme; kategori bazlı filtreleme ve profil yönetimi.
- **Dashboard:** Oturum açmış kullanıcıya ait mesaj istatistiklerinin, grafiklerin ve son mesajların dinamik olarak görüntülendiği alan.

Tüm mesaj sorguları oturum açan kullanıcının e-posta adresiyle sınırlandırılır; kimse URL veya istek parametresini değiştirerek başkasının mesajını görüntüleyemez ya da değiştiremez. E-posta gönderimi merkezi bir servis üzerinden yürütülür; SMTP ayarları Options Pattern ve Dependency Injection ile yönetilir, parola User Secrets'ta tutulur.

---

## ✨ Özellikler

### 👤 Kullanıcı & Kimlik Yönetimi
- ASP.NET Core Identity ile kayıt, giriş ve çıkış işlemleri
- Kayıt sırasında **6 haneli e-posta doğrulama kodu**; doğrulanmadan giriş yapılamaz
- Kodu tekrar gönderme (60 sn bekleme süresi ile)
- **Şifremi unuttum:** e-postaya tek kullanımlık, 1 saat geçerli şifre yenileme bağlantısı
- Geçersiz / süresi dolmuş / kullanılmış bağlantıların güvenli şekilde ele alınması
- Profilden şifre değiştirme, şifre gücü göstergesi
- Ad, soyad, hakkımda ve **profil fotoğrafı** güncelleme
- 5 hatalı girişte hesabın 5 dakika kilitlenmesi
- Türkçe Identity hata mesajları
- **401 / 403 / 404** hata sayfaları

### ✉️ Mesaj Yönetimi
- **Gelen Kutusu:** yalnızca oturum açan alıcıya gelen mesajlar
- **Gönderilenler, Taslaklar, Yıldızlı Mesajlar, Arşiv, Çöp Kutusu**
- Mesaj detayı; okundu / okunmadı, yıldızlama
- **Çoklu alıcı, CC ve BCC** (BCC listesini yalnızca gönderen görür)
- **Dosya ekleri:** sürükle-bırak yükleme, yetki kontrollü indirme
- Yanıtla, **Tümünü Yanıtla**, İlet (ekler de iletilir)
- Taslak kaydetme, düzenleme ve gönderme
- Çöp kutusuna taşıma, geri alma, kalıcı silme, çöpü boşaltma
- Arşivleme / arşivden çıkarma
- Arama, kategori filtresi, tarihe göre sıralama, okunmamış / yıldızlı / ekli filtreleri, sayfalama
- Toplu işlemler (okundu, okunmadı, arşivle, sil)
- Zengin metin editörü (kalın, italik, liste, bağlantı, renk, hizalama)
- Uygulamaya kayıtlı alıcılara uygulama içi teslim, kayıtlı olmayan adreslere **SMTP ile gerçek e-posta**

### 🔔 Bildirimler
- Navbar'da okunmamış son 5 mesaj
- Sayfa açıkken yeni mesaj geldiğinde anlık bildirim ve rozet güncellemesi

### 📊 Dashboard & İstatistikler
- Gelen, gönderilen, okunmamış, yıldızlı ve taslak mesaj sayıları (gerçek verilerden)
- Son 7 / 30 güne ait gelen ve gönderilen mesaj aktivite grafiği
- Kategori bazlı mesaj dağılımı (doughnut grafik)
- Son gelen mesajlar ve en sık yazışılan kişiler
- Hızlı işlemler ve hesap özeti

### 📬 E-Posta Altyapısı
- MailKit ve MimeKit ile SMTP üzerinden e-posta gönderimi
- HTML ve düz metin e-posta şablonları
- Merkezi `MailService` yapısı, `IOptions<MailSettings>` ile ayar yönetimi
- SMTP parolasının **User Secrets** üzerinden saklanması

---

## 🧰 Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Framework | ASP.NET Core MVC (.NET 9) |
| Dil | C# |
| ORM | Entity Framework Core 9 (Code First) |
| Veritabanı | Microsoft SQL Server |
| Kimlik Yönetimi | ASP.NET Core Identity |
| E-Posta | MailKit, MimeKit, SMTP (Gmail) |
| Güvenlik | HtmlSanitizer (XSS), AntiForgery (CSRF) |
| Ön yüz | Razor Views, HTML5, CSS3, JavaScript |
| UI | Bootstrap 5, Bootstrap Icons |
| Grafikler | Chart.js |
| Mimari | MVC, ViewComponents, Service katmanı |
| Bağımlılık Yönetimi | Dependency Injection, Options Pattern |
| Gizli Bilgiler | .NET User Secrets |

---

## 🏗️ Proje Mimarisi

```
MYAcedemy_IdentitiyEmailProject/
│
├── Controllers/
│   ├── RegisterController.cs        # Kayıt
│   ├── ConfirmMailController.cs     # 6 haneli e-posta doğrulama
│   ├── LoginController.cs           # Giriş / çıkış
│   ├── PasswordController.cs        # Şifremi unuttum / şifre yenileme
│   ├── DashboardController.cs       # İstatistikler ve grafikler
│   ├── MessageController.cs         # Klasörler, detay, yeni mesaj, ekler, toplu işlemler
│   ├── ProfileController.cs         # Profil, fotoğraf, şifre değiştirme
│   └── ErrorPagesController.cs      # 401 / 403 / 404
│
├── Entites/
│   ├── AppUser.cs                   # IdentityUser + Ad, Soyad, Açıklama, Fotoğraf, Doğrulama kodu
│   ├── Message.cs                   # Mesaj (her satır bir alıcının kopyası)
│   ├── MessageAttachment.cs         # Ek dosyalar
│   └── Category.cs
│
├── Models/                          # ViewModel'ler
├── Services/
│   ├── MailService.cs               # SMTP gönderimi
│   ├── MailSettings.cs              # Options Pattern
│   ├── MessageService.cs            # Kullanıcıya özel klasör sorguları
│   ├── AttachmentService.cs         # Ek dosya saklama / temizleme
│   ├── ContentSanitizer.cs          # XSS koruması
│   └── TurkishIdentityErrorDescriber.cs
├── Helpers/MailHelper.cs
├── ViewComponents/                  # Sidebar, Navbar, Register bileşenleri
├── Views/
├── Context/EmailContext.cs
├── Migrations/
├── Database/SeedData.sql            # Demo verileri
├── App_Data/attachments/            # Ek dosyaları (wwwroot dışında)
├── wwwroot/
├── appsettings.json
└── Program.cs
```

---

## 🗃️ Veri Modeli

| Varlık | Açıklama |
|---|---|
| **AppUser** | ASP.NET Core Identity kullanıcı modelinden türetilir. Ad, soyad, açıklama, profil görseli ve e-posta doğrulama kodu alanlarını içerir. |
| **Message** | Konu, içerik, gönderen / alıcı e-postası, Kime / CC / BCC listeleri, gönderim tarihi, taslak bilgisi ve kategoriyi tutar. Gönderen ve alıcının okundu, yıldız, arşiv ve çöp durumları **birbirinden bağımsızdır**. |
| **MessageAttachment** | Mesaj ekleri. Dosyalar `App_Data/attachments` klasöründe rastgele adla saklanır; doğrudan URL ile erişilemez. |
| **Category** | Mesajların kategorilere ayrılmasını sağlar. |

Birden fazla alıcıya gönderilen mesajda her alıcı için ayrı bir kopya oluşturulur; böylece her alıcı mesajı kendi kutusunda bağımsız olarak yönetir. Durumlar: `0` Aktif · `1` Çöp Kutusu · `2` Kalıcı silindi · `3` Arşiv.

---

## ⚙️ Kurulum ve Çalıştırma

### Gereksinimler
- .NET 9 SDK
- Microsoft SQL Server / SQL Server Express
- Visual Studio 2022 veya .NET destekleyen bir IDE
- E-posta gönderimi için SMTP hesabı (Gmail kullanılıyorsa uygulama parolası)

### Adımlar

**1. Repoyu klonlayın**
```bash
git clone https://github.com/EmreKaya34/IdentityEmailProject.git
cd IdentityEmailProject/MYAcedemy_IdentitiyEmailProject
```

**2. Veritabanı bağlantısını yapılandırın**

`appsettings.json` içindeki bağlantı dizesini kendi SQL Server'ınıza göre düzenleyin:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=IdentitiyEmailDb;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

**3. E-posta ayarlarını yapılandırın**

`appsettings.json` içinde SMTP sunucusu ve gönderen adı tanımlıdır:
```json
{
  "MailSettings": {
    "Host": "smtp.gmail.com",
    "Port": 587,
    "SenderName": "Mailora Yönetim Paneli",
    "SenderAddress": "",
    "AppPassword": ""
  }
}
```

**4. SMTP adresini ve parolasını User Secrets ile ekleyin**
```bash
dotnet user-secrets set "MailSettings:SenderAddress" "ornek@gmail.com"
dotnet user-secrets set "MailSettings:AppPassword" "GMAIL_UYGULAMA_PAROLANIZ"
```
Gmail kullanıyorsanız normal hesap parolanız yerine [uygulama parolası](https://myaccount.google.com/apppasswords) oluşturun.

**5. Veritabanını oluşturun**
```bash
dotnet ef database update
```
Visual Studio Package Manager Console üzerinden `Update-Database` da kullanılabilir. Migration'lar tabloları ve 10 varsayılan kategoriyi oluşturur.

**6. (İsteğe bağlı) Demo verilerini yükleyin**

`Database/SeedData.sql` dosyasını SSMS'te çalıştırın. 5 demo kullanıcı, roller ve örnek mesajlar eklenir.

| Kullanıcı adı | Şifre |
|---|---|
| `ceren`, `alperen`, `aysegul`, `oguz`, `emirhan` | `Mailora.123` |

**7. Uygulamayı çalıştırın**
```bash
dotnet run
```

---

## 🔐 Güvenlik

- SMTP parolası kaynak kodda değil, **User Secrets**'ta tutulur.
- Tüm POST isteklerinde **AntiForgery** (CSRF) token kontrolü yapılır.
- Zengin metin içeriği kaydedilmeden önce **HtmlSanitizer** ile temizlenir (XSS koruması).
- Her mesaj sorgusu oturum açan kullanıcıyla sınırlıdır; başkasının mesajına erişim **403** döndürür.
- Şifre sıfırlama bağlantıları Identity token'ları ile üretilir: 1 saat geçerli ve tek kullanımlık.
- Şifre sıfırlama ekranı, hangi e-posta adreslerinin kayıtlı olduğunu açığa çıkarmaz.
- Ek dosyaları wwwroot dışında tutulur ve yalnızca yetkili kullanıcı tarafından indirilebilir; çalıştırılabilir dosyalar kabul edilmez.
- Profil fotoğrafı yalnızca görsel olabilir (en fazla 2 MB) ve rastgele adla kaydedilir.

---

## 🛣️ Geliştirme Planı (Roadmap)

- [x] ASP.NET Core Identity ile kullanıcı yönetimi
- [x] E-posta doğrulama ve şifre sıfırlama e-postaları
- [x] SMTP e-posta servisinin merkezi hale getirilmesi
- [x] Gelen / gönderilen mesaj yönetimi
- [x] Yıldızlılar, taslaklar, arşiv ve çöp kutusu
- [x] Kategori bazlı mesaj yönetimi
- [x] Kullanıcıya özel dashboard ve istatistikler
- [x] Mesajlar için arama ve filtreleme
- [x] E-posta ekleri ve dosya yönetimi
- [x] Çoklu alıcı, CC / BCC
- [x] Yeni mesaj bildirimleri
- [ ] SignalR ile gerçek zamanlı bildirim altyapısı
- [ ] Rol bazlı yönetim paneli
- [ ] Karanlık tema

---

## 👨‍💻 Geliştirici

**Emre Kaya**

- GitHub: https://github.com/EmreKaya34

⭐ Projeyi beğendiyseniz yıldız vermeyi unutmayın!
