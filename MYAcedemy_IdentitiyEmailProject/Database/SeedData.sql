/* =====================================================================
   MAILORA — DEMO VERİLERİ
   Kullanım: önce "Update-Database" ile tabloları oluşturun, sonra bu script'i
   SSMS'te IdentitiyEmailDb üzerinde çalıştırın.
   Script tekrar çalıştırılabilir: var olan kayıtları ikinci kez eklemez.

   Demo kullanıcılar (hepsinin şifresi: Mailora.123, e-postaları doğrulanmış):
     ceren, alperen, aysegul, oguz, emirhan
   Ek dosyaları: App_Data/attachments/seed-*.* (projede hazır gelir)
   ===================================================================== */
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;

DECLARE @emre    nvarchar(256) = N'emreekkaya718@gmail.com';
DECLARE @ceren   nvarchar(256) = N'ceren@gmail.com';
DECLARE @alperen nvarchar(256) = N'alperen@gmail.com';
DECLARE @aysegul nvarchar(256) = N'aysegul@gmail.com';
DECLARE @oguz    nvarchar(256) = N'oguz@gmail.com';
DECLARE @emirhan nvarchar(256) = N'emirhan@gmail.com';
DECLARE @now datetime2 = GETDATE();

/* ---------------------------------------------------------------------
   1) KATEGORİLER (migration da ekler; eksik olan varsa tamamlanır)
   --------------------------------------------------------------------- */
INSERT INTO Categories (CategoryName)
SELECT v.Name FROM (VALUES (N'İş ve Kariyer'), (N'Kişisel'), (N'Finans'), (N'Sosyal ve Etkinlik'), (N'Bildirimler'),
                           (N'Duyurular'), (N'Eğitim'), (N'Alışveriş'), (N'Seyahat'), (N'Teknoloji')) v(Name)
WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.CategoryName = v.Name);

/* ---------------------------------------------------------------------
   2) KULLANICILAR (AspNetUsers) — şifre: Mailora.123
   --------------------------------------------------------------------- */
INSERT INTO AspNetUsers (Id, Name, Surname, Description, ImageUrl, ValidCode, UserName, NormalizedUserName, Email, NormalizedEmail,
                         EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, PhoneNumber, PhoneNumberConfirmed,
                         TwoFactorEnabled, LockoutEnd, LockoutEnabled, AccessFailedCount)
SELECT CONVERT(nvarchar(450), NEWID()), v.Name, v.Surname, v.Descr, NULL, NULL, v.UserName, UPPER(v.UserName COLLATE Latin1_General_CI_AS), v.Email, UPPER(v.Email COLLATE Latin1_General_CI_AS),
       1, v.Hash, REPLACE(CONVERT(nvarchar(36), NEWID()), '-', ''), CONVERT(nvarchar(36), NEWID()), v.Phone, 0,
       0, NULL, 1, 0
FROM (VALUES
    (N'Ceren',   N'Yılmaz', N'Backend geliştirici · ASP.NET Core ve SQL Server',  N'ceren',   @ceren,   N'+90 532 111 22 33', N'AQAAAAIAAYagAAAAEPcadqnzqZ6oW2g217rzNr5A5svsiS9AJE9HPgMVztguYLBMaMQ6v2aSOk8dc7Di/Q=='),
    (N'Alperen', N'Demir',  N'Proje yöneticisi · Scrum Master',                    N'alperen', @alperen, N'+90 533 222 33 44', N'AQAAAAIAAYagAAAAEHP+Hjpd/DgwD1j3yFIBUhDGACiYsKcfmY04H7QE6/2dhGkPu3FbTxH2LtViCCyQPA=='),
    (N'Ayşegül', N'Kara',   N'Frontend geliştirici · UI/UX meraklısı',             N'aysegul', @aysegul, N'+90 534 333 44 55', N'AQAAAAIAAYagAAAAEGxBlo9vckPHgB5ZHg5f7hvdneXfsd62R1HHbhNADw4xLNgUDFO1w+eaVNsQcQM9ig=='),
    (N'Oğuz',    N'Aydın',  N'Sistem yöneticisi · DevOps',                         N'oguz',    @oguz,    N'+90 535 444 55 66', N'AQAAAAIAAYagAAAAEMme8QVspwL8v6HUIvcNeCJ0SlNdWki4jDG7hBoT3buMtkMOt9chSfU/hXX8Cp7w/Q=='),
    (N'Emirhan', N'Çelik',  N'Yazılım eğitmeni · Mikroservis ve bulut mimarileri', N'emirhan', @emirhan, N'+90 536 555 66 77', N'AQAAAAIAAYagAAAAEKAjKOzk16m89Jpf3KdBTn8NpgnUaDeSQGZrpa1qM0ai+ORCprI3fYcFc/rGEdLcjQ==')
) v(Name, Surname, Descr, UserName, Email, Phone, Hash)
WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers u WHERE u.NormalizedUserName = UPPER(v.UserName COLLATE Latin1_General_CI_AS) OR u.NormalizedEmail = UPPER(v.Email COLLATE Latin1_General_CI_AS));

-- Ana kullanıcının profil açıklaması
UPDATE AspNetUsers SET Description = N'Bootcamp 12. dönem · ASP.NET Core geliştirici'
WHERE NormalizedUserName = N'EMRE01' AND Description IS NULL;

/* ---------------------------------------------------------------------
   3) ROLLER (AspNetRoles) ve KULLANICI-ROL (AspNetUserRoles)
   --------------------------------------------------------------------- */
INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
SELECT CONVERT(nvarchar(450), NEWID()), v.Name, UPPER(v.Name COLLATE Latin1_General_CI_AS), CONVERT(nvarchar(36), NEWID())
FROM (VALUES (N'Admin'), (N'Member')) v(Name)
WHERE NOT EXISTS (SELECT 1 FROM AspNetRoles r WHERE r.NormalizedName = UPPER(v.Name COLLATE Latin1_General_CI_AS));

-- Emre01 → Admin, diğer tüm kullanıcılar → Member
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id
FROM AspNetUsers u
JOIN AspNetRoles r ON r.NormalizedName = CASE WHEN u.NormalizedUserName = N'EMRE01' THEN N'ADMIN' ELSE N'MEMBER' END
WHERE NOT EXISTS (SELECT 1 FROM AspNetUserRoles ur WHERE ur.UserId = u.Id AND ur.RoleId = r.Id);

/* ---------------------------------------------------------------------
   4) ROL ve KULLANICI CLAIM'LERİ (AspNetRoleClaims, AspNetUserClaims)
   --------------------------------------------------------------------- */
INSERT INTO AspNetRoleClaims (RoleId, ClaimType, ClaimValue)
SELECT r.Id, v.ClaimType, v.ClaimValue
FROM (VALUES (N'ADMIN',  N'Permission', N'Messages.Manage'),
             (N'ADMIN',  N'Permission', N'Categories.Manage'),
             (N'ADMIN',  N'Permission', N'Users.View'),
             (N'MEMBER', N'Permission', N'Messages.Send'),
             (N'MEMBER', N'Permission', N'Messages.Read')) v(RoleName, ClaimType, ClaimValue)
JOIN AspNetRoles r ON r.NormalizedName = v.RoleName
WHERE NOT EXISTS (SELECT 1 FROM AspNetRoleClaims rc WHERE rc.RoleId = r.Id AND rc.ClaimType = v.ClaimType AND rc.ClaimValue = v.ClaimValue);

INSERT INTO AspNetUserClaims (UserId, ClaimType, ClaimValue)
SELECT u.Id, v.ClaimType, v.ClaimValue
FROM (VALUES (N'EMRE01',  N'Department', N'Yazılım Geliştirme'),
             (N'EMRE01',  N'Title',      N'Takım Lideri'),
             (N'CEREN',   N'Department', N'Yazılım Geliştirme'),
             (N'ALPEREN', N'Department', N'Proje Yönetimi'),
             (N'AYSEGUL', N'Department', N'Tasarım'),
             (N'OGUZ',    N'Department', N'Bilgi İşlem'),
             (N'EMIRHAN', N'Department', N'Eğitim')) v(UserName, ClaimType, ClaimValue)
JOIN AspNetUsers u ON u.NormalizedUserName = v.UserName
WHERE NOT EXISTS (SELECT 1 FROM AspNetUserClaims uc WHERE uc.UserId = u.Id AND uc.ClaimType = v.ClaimType);

/* ---------------------------------------------------------------------
   5) MESAJLAR
   Her satır bir alıcının kopyasıdır. Çok alıcılı mesajda gönderen yalnızca
   ilk kopyayı görür (diğerlerinde SenderStatus = 2).
   Durumlar: 0 Aktif · 1 Çöp · 2 Kalıcı silindi · 3 Arşiv
   RecipientType: 0 Kime · 1 CC · 2 BCC
   --------------------------------------------------------------------- */
DECLARE @seed TABLE (
    Subject nvarchar(200), Body nvarchar(max), Sender nvarchar(256), Receiver nvarchar(256), RType int,
    ToList nvarchar(2000), CcList nvarchar(2000), BccList nvarchar(2000), MinutesAgo int,
    IsDraft bit, IsRead bit, StarR bit, StarS bit, SStatus int, RStatus int, Cat nvarchar(100));

INSERT INTO @seed VALUES
-- ---- Demo kullanıcılar arasındaki mesajlar ----
(N'Yeni Proje İçin Toplantı', N'<p>Merhaba Alperen,</p><p>Yeni başlayacağımız yazılım projesinin detaylarını görüşmek için yarın saat 14.00 uygun musun? Projenin kapsamını ve görev dağılımını birlikte değerlendirebiliriz.</p>', @ceren, @alperen, 0, @alperen, NULL, NULL, 36000, 0, 1, 1, 0, 0, 0, N'İş ve Kariyer'),
(N'İş Görüşmesi Hakkında', N'<p>Merhaba Ceren,</p><p>Geçen hafta gerçekleştirdiğimiz iş görüşmesi oldukça olumlu geçti. İnsan kaynakları ekibinden gelecek geri bildirimi bekliyorum.</p>', @alperen, @ceren, 0, @ceren, NULL, NULL, 34500, 0, 0, 0, 0, 0, 0, N'İş ve Kariyer'),
(N'Hafta Sonu Planımız', N'<p>Selam Ayşegül,</p><p>Hafta sonu birlikte kahvaltı yapalım mı? Cumartesi sabahı sahilde güzel bir mekan buldum. Uygunsan rezervasyon yaptıracağım.</p>', @emirhan, @aysegul, 0, @aysegul, NULL, NULL, 33000, 0, 1, 0, 0, 0, 0, N'Kişisel'),
(N'Doğum Günün Kutlu Olsun', N'<p>Sevgili Oğuz,</p><p>Doğum gününü en içten dileklerimle kutluyorum. Nice güzel yıllara! 🎉</p>', @aysegul, @oguz, 0, @oguz, NULL, NULL, 31500, 0, 0, 1, 0, 0, 0, N'Kişisel'),
(N'Ortak Harcamaların Listesi', N'<p>Merhaba Emirhan,</p><p>Geçen ay gerçekleştirdiğimiz ortak harcamaları Excel dosyasında topladım. Toplam tutar ve kişi başına düşen miktar belli oldu.</p>', @oguz, @emirhan, 0, @emirhan, NULL, NULL, 30000, 0, 1, 0, 0, 0, 0, N'Finans'),
(N'Ödeme Planı Hakkında', N'<p>Merhaba Ceren,</p><p>Eğitim programı için hazırladığımız ödeme planını güncelledim. İlk ödemenin 15 Aralık tarihinde yapılması gerekiyor.</p>', @aysegul, @ceren, 0, @ceren, NULL, NULL, 28500, 0, 0, 1, 0, 0, 0, N'Finans'),
(N'Cuma Akşamı Sinema Etkinliği', N'<p>Arkadaşlar, cuma akşamı yeni çıkan filmi izlemeyi düşünüyorum. Saat 20.00 seansına bilet alabiliriz.</p>', @alperen, @oguz, 0, @oguz, NULL, NULL, 27000, 0, 1, 0, 0, 0, 0, N'Sosyal ve Etkinlik'),
(N'Yazılım Etkinliğine Davet', N'<p>Merhaba Alperen,</p><p>Önümüzdeki hafta düzenlenecek yazılım geliştirici buluşmasına kayıt yaptırdım. Yapay zeka, bulut teknolojileri ve mikroservis mimarileri konuşulacak.</p>', @emirhan, @alperen, 0, @alperen, NULL, NULL, 25500, 0, 0, 1, 0, 0, 0, N'Sosyal ve Etkinlik'),
(N'Proje Dosyaları Güncellendi', N'<p>Merhaba Ayşegül,</p><p>Projenin dokümantasyon dosyalarını güncelledim. Özellikle <b>API dokümantasyonuna</b> göz atmanı öneriyorum.</p>', @ceren, @aysegul, 0, @aysegul, NULL, NULL, 24000, 0, 1, 0, 0, 0, 0, N'Bildirimler'),
(N'Toplantı Saati Değişikliği', N'<p>Merhaba Oğuz,</p><p>Yarın saat 10.00 için planladığımız toplantı <b>11.30</b> olarak güncellendi.</p>', @alperen, @oguz, 0, @oguz, NULL, NULL, 22500, 0, 0, 0, 0, 0, 0, N'Bildirimler'),
(N'Yeni Eğitim Programı Başlıyor', N'<p>Merhaba Emirhan,</p><p>ASP.NET Core ve React teknolojilerini kapsayan yeni eğitim programımız önümüzdeki pazartesi başlıyor.</p>', @ceren, @emirhan, 0, @emirhan, NULL, NULL, 21000, 0, 1, 1, 0, 0, 0, N'Duyurular'),
(N'Ofis Çalışma Saatleri Güncellendi', N'<p>Merhaba Ayşegül,</p><p>Aralık ayından itibaren ofis çalışma saatlerimiz 09.00 ile 18.00 arasında olacaktır.</p>', @oguz, @aysegul, 0, @aysegul, NULL, NULL, 19500, 0, 0, 0, 0, 0, 0, N'Duyurular'),
(N'Veritabanı Sınavı Hazırlığı', N'<p>Selam Ceren,</p><p>SQL Server sınavına hazırlanıyorum. Özellikle JOIN, GROUP BY, Stored Procedure ve Trigger konularında örneklere ihtiyacım var.</p>', @emirhan, @ceren, 0, @ceren, NULL, NULL, 18000, 0, 0, 0, 0, 0, 0, N'Eğitim'),
(N'Yeni Laptop Önerisi', N'<p>Merhaba Emirhan,</p><p>Yazılım geliştirmek için yeni bir bilgisayar almayı düşünüyorum. En az 32 GB RAM istiyorum. Önerin var mı?</p>', @alperen, @emirhan, 0, @emirhan, NULL, NULL, 16500, 0, 1, 0, 0, 0, 0, N'Alışveriş'),
(N'Klavye ve Monitör Siparişi', N'<p>Merhaba Oğuz,</p><p>Mekanik klavye ve 27 inç monitör için sipariş oluşturdum. Ürünlerin hafta sonuna kadar teslim edilmesi bekleniyor.</p>', @ceren, @oguz, 0, @oguz, NULL, NULL, 15000, 0, 0, 1, 0, 0, 0, N'Alışveriş'),
(N'İstanbul Gezi Planı', N'<p>Selam Ayşegül,</p><p>Gelecek ay İstanbul için kısa bir gezi planlıyorum. Galata, Karaköy ve Balat''ı gezmek istiyorum.</p>', @oguz, @aysegul, 0, @aysegul, NULL, NULL, 13500, 0, 1, 0, 0, 0, 0, N'Seyahat'),
(N'Uçak Biletleri Hakkında', N'<p>Merhaba Ceren,</p><p>Aralık ayındaki Almanya seyahati için Hamburg uçuşlarında uygun seçenekler buldum.</p>', @aysegul, @ceren, 0, @ceren, NULL, NULL, 12000, 0, 0, 1, 0, 0, 0, N'Seyahat'),
(N'Mikroservis Mimarisi Üzerine', N'<p>Merhaba Oğuz,</p><p>Monolit mimariden mikroservis mimarisine geçmeyi düşünüyorum. Docker, RabbitMQ ve API Gateway kullanarak servisleri ayırabiliriz.</p>', @emirhan, @oguz, 0, @oguz, NULL, NULL, 10500, 0, 1, 1, 0, 0, 0, N'Teknoloji'),
(N'Yapay Zeka Entegrasyonu', N'<p>Merhaba Ceren,</p><p>ASP.NET Core projesine yapay zeka destekli bir asistan eklemek istiyorum. Mimari konusunda fikir alışverişi yapabilir miyiz?</p>', @oguz, @ceren, 0, @ceren, NULL, NULL, 9000, 0, 0, 1, 0, 0, 0, N'Teknoloji'),

-- ---- Emre01'in GELEN KUTUSU ----
(N'Sprint 15 Planlama Toplantısı', N'<p>Merhaba Emre,</p><p>Sprint 15 planlama toplantısı <b>pazartesi 10.00</b>''da. Gündem:</p><ul><li>Mailora arşiv özelliği</li><li>Dosya eki limitleri</li><li>Bildirim altyapısı</li></ul><p>Görüşmek üzere.</p>', @alperen, @emre, 0, @emre, NULL, NULL, 45, 0, 0, 0, 0, 0, 0, N'İş ve Kariyer'),
(N'Kod İnceleme Talebi', N'<p>Selam Emre,</p><p>Identity tarafındaki şifre sıfırlama akışını yeniden yazdım. Pull request''i inceleyebilir misin?</p>', @ceren, @emre, 0, @emre, NULL, NULL, 180, 0, 0, 1, 0, 0, 0, N'Teknoloji'),
(N'Aralık Bütçesi', N'<p>Merhaba Emre,</p><p>Aralık ayı ekip bütçesini ekte paylaşıyorum. Onay verirsen finans ekibine iletirim.</p>', @oguz, @emre, 0, @emre, NULL, NULL, 1500, 0, 1, 1, 0, 0, 0, N'Finans'),
(N'Yeni Tasarım Taslakları', N'<p>Merhaba Emre,</p><p>Gelen kutusu ve mesaj detayı için yeni tasarım taslaklarını hazırladım. Renk paletinde lavanta tonlarını korudum.</p>', @aysegul, @emre, 0, @emre, NULL, NULL, 2900, 0, 1, 0, 0, 0, 0, N'İş ve Kariyer'),
(N'Docker Eğitimi Kayıtları', N'<p>Merhaba,</p><p>Docker ve Kubernetes eğitimi kayıtları açıldı. Kontenjan 20 kişi ile sınırlı.</p>', @emirhan, @emre, 0, @emre, NULL, NULL, 4400, 0, 1, 0, 0, 0, 3, N'Eğitim'),
(N'Kampanya: Kulaklık İndirimi', N'<p>Ofis için toplu kulaklık siparişinde %30 indirim fırsatı var. İlgilenen var mı?</p>', @oguz, @emre, 0, @emre, NULL, NULL, 7200, 0, 1, 0, 0, 0, 1, N'Alışveriş'),

-- ---- Çok alıcılı mesaj: Ceren → Kime: Emre, Oğuz · CC: Emirhan ----
(N'Yılsonu Ekip Yemeği', N'<p>Merhaba ekip,</p><p>Yılsonu yemeği için <b>20 Aralık Cuma 19.30</b> tarihinde Moda''daki restoranda rezervasyon yaptım. Katılım durumunuzu bu mesajı yanıtlayarak bildirir misiniz?</p>', @ceren, @emre, 0, N'emreekkaya718@gmail.com, oguz@gmail.com', @emirhan, NULL, 300, 0, 0, 0, 0, 0, 0, N'Sosyal ve Etkinlik'),
(N'Yılsonu Ekip Yemeği', N'<p>Merhaba ekip,</p><p>Yılsonu yemeği için <b>20 Aralık Cuma 19.30</b> tarihinde Moda''daki restoranda rezervasyon yaptım. Katılım durumunuzu bu mesajı yanıtlayarak bildirir misiniz?</p>', @ceren, @oguz, 0, N'emreekkaya718@gmail.com, oguz@gmail.com', @emirhan, NULL, 300, 0, 0, 0, 0, 2, 0, N'Sosyal ve Etkinlik'),
(N'Yılsonu Ekip Yemeği', N'<p>Merhaba ekip,</p><p>Yılsonu yemeği için <b>20 Aralık Cuma 19.30</b> tarihinde Moda''daki restoranda rezervasyon yaptım. Katılım durumunuzu bu mesajı yanıtlayarak bildirir misiniz?</p>', @ceren, @emirhan, 1, N'emreekkaya718@gmail.com, oguz@gmail.com', @emirhan, NULL, 300, 0, 0, 0, 0, 2, 0, N'Sosyal ve Etkinlik'),

-- ---- Emre01'in GÖNDERDİKLERİ ----
(N'Kod İnceleme Hakkında', N'<p>Merhaba Ceren,</p><p>PR''ı inceledim, birkaç küçük öneri dışında harika görünüyor. Yorumları GitHub''a ekledim.</p>', @emre, @ceren, 0, @ceren, NULL, NULL, 120, 0, 0, 0, 1, 0, 0, N'Teknoloji'),
(N'Tasarımlar Çok Güzel Olmuş', N'<p>Ayşegül merhaba,</p><p>Taslakları inceledim, özellikle detay sayfası çok iyi. Pazartesi ekiple paylaşalım.</p>', @emre, @aysegul, 0, @aysegul, NULL, NULL, 2700, 0, 1, 0, 0, 0, 0, N'İş ve Kariyer'),
-- Çok alıcılı: Emre → Kime: Alperen, Oğuz · CC: Ceren · BCC: Ayşegül (ekli)
(N'Proje Planı ve Toplantı Notları', N'<p>Merhaba ekip,</p><p>Sprint 15 proje planını ve geçen haftaki toplantı notlarını ekte paylaşıyorum. Sorunuz olursa yazabilirsiniz.</p>', @emre, @alperen, 0, N'alperen@gmail.com, oguz@gmail.com', @ceren, @aysegul, 1440, 0, 1, 0, 1, 0, 0, N'İş ve Kariyer'),
(N'Proje Planı ve Toplantı Notları', N'<p>Merhaba ekip,</p><p>Sprint 15 proje planını ve geçen haftaki toplantı notlarını ekte paylaşıyorum. Sorunuz olursa yazabilirsiniz.</p>', @emre, @oguz, 0, N'alperen@gmail.com, oguz@gmail.com', @ceren, @aysegul, 1440, 0, 0, 0, 0, 2, 0, N'İş ve Kariyer'),
(N'Proje Planı ve Toplantı Notları', N'<p>Merhaba ekip,</p><p>Sprint 15 proje planını ve geçen haftaki toplantı notlarını ekte paylaşıyorum. Sorunuz olursa yazabilirsiniz.</p>', @emre, @ceren, 1, N'alperen@gmail.com, oguz@gmail.com', @ceren, @aysegul, 1440, 0, 1, 0, 0, 2, 0, N'İş ve Kariyer'),
(N'Proje Planı ve Toplantı Notları', N'<p>Merhaba ekip,</p><p>Sprint 15 proje planını ve geçen haftaki toplantı notlarını ekte paylaşıyorum. Sorunuz olursa yazabilirsiniz.</p>', @emre, @aysegul, 2, N'alperen@gmail.com, oguz@gmail.com', @ceren, @aysegul, 1440, 0, 0, 0, 0, 2, 0, N'İş ve Kariyer'),
(N'Bütçe Onayı', N'<p>Oğuz merhaba,</p><p>Aralık bütçesini onaylıyorum, finans ekibine iletebilirsin.</p>', @emre, @oguz, 0, @oguz, NULL, NULL, 1380, 0, 1, 0, 0, 3, 0, N'Finans'),

-- ---- Emre01'in TASLAĞI ----
(N'Yılsonu Yemeği Katılım', N'<p>Ceren merhaba,</p><p>Yılsonu yemeğine katılıyorum. Bir de </p>', @emre, NULL, 0, @ceren, NULL, NULL, 30, 1, 0, 0, 0, 0, 0, N'Sosyal ve Etkinlik');

INSERT INTO Messages (Subject, MessageDetail, SenderEmail, ReceiverEmail, RecipientType, ToList, CcList, BccList, SendDate,
                      IsDraft, IsRead, IsStarredByReceiver, IsStarredBySender, SenderStatus, ReceiverStatus, CategoryId)
SELECT s.Subject, s.Body, s.Sender, s.Receiver, s.RType, s.ToList, s.CcList, s.BccList, DATEADD(MINUTE, -s.MinutesAgo, @now),
       s.IsDraft, s.IsRead, s.StarR, s.StarS, s.SStatus, s.RStatus, c.CategoryId
FROM @seed s
LEFT JOIN Categories c ON c.CategoryName = s.Cat
WHERE NOT EXISTS (SELECT 1 FROM Messages m
                  WHERE m.Subject = s.Subject AND m.SenderEmail = s.Sender
                    AND ISNULL(m.ReceiverEmail, N'') = ISNULL(s.Receiver, N'') AND m.IsDraft = s.IsDraft);

/* ---------------------------------------------------------------------
   6) EKLER (MessageAttachments)
   Dosyalar: App_Data/attachments/seed-*.*  — çok alıcılı mesajın her kopyası aynı dosyayı gösterir
   --------------------------------------------------------------------- */
DECLARE @att TABLE (Subject nvarchar(200), Sender nvarchar(256), FileName nvarchar(255), StoredName nvarchar(100), ContentType nvarchar(150), Size bigint);
INSERT INTO @att VALUES
(N'Proje Planı ve Toplantı Notları', @emre,    N'Sprint15_Proje_Plani.txt',  N'seed-proje-plani.txt',       N'text/plain', 0),
(N'Proje Planı ve Toplantı Notları', @emre,    N'Toplanti_Notlari.txt',      N'seed-toplanti-notlari.txt',  N'text/plain', 0),
(N'Aralık Bütçesi',                  @oguz,    N'Aralik_Butcesi.csv',        N'seed-butce.csv',             N'text/csv',   0),
(N'Ortak Harcamaların Listesi',      @oguz,    N'Ortak_Harcamalar.csv',      N'seed-butce.csv',             N'text/csv',   0),
(N'Proje Dosyaları Güncellendi',     @ceren,   N'API_Dokumantasyonu.txt',    N'seed-api-dokumantasyon.txt', N'text/plain', 0);

INSERT INTO MessageAttachments (MessageId, FileName, StoredName, ContentType, Size)
SELECT m.MessageId, a.FileName, a.StoredName, a.ContentType,
       CASE a.StoredName WHEN N'seed-proje-plani.txt' THEN 507 WHEN N'seed-toplanti-notlari.txt' THEN 415
                         WHEN N'seed-butce.csv' THEN 207 ELSE 476 END
FROM @att a
JOIN Messages m ON m.Subject = a.Subject AND m.SenderEmail = a.Sender AND m.IsDraft = 0
WHERE NOT EXISTS (SELECT 1 FROM MessageAttachments x WHERE x.MessageId = m.MessageId AND x.StoredName = a.StoredName);

/* ---------------------------------------------------------------------
   ÖZET
   --------------------------------------------------------------------- */
SELECT N'AspNetUsers' AS Tablo, COUNT(*) AS Satir FROM AspNetUsers
UNION ALL SELECT N'AspNetRoles', COUNT(*) FROM AspNetRoles
UNION ALL SELECT N'AspNetUserRoles', COUNT(*) FROM AspNetUserRoles
UNION ALL SELECT N'AspNetRoleClaims', COUNT(*) FROM AspNetRoleClaims
UNION ALL SELECT N'AspNetUserClaims', COUNT(*) FROM AspNetUserClaims
UNION ALL SELECT N'Categories', COUNT(*) FROM Categories
UNION ALL SELECT N'Messages', COUNT(*) FROM Messages
UNION ALL SELECT N'MessageAttachments', COUNT(*) FROM MessageAttachments;
