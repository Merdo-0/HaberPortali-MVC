# Haber Portalı — ASP.NET Core MVC Final Projesi

ASP.NET Core MVC (.NET 8), Entity Framework Core (Code-First), ASP.NET Core Identity ve SignalR teknolojileri kullanılarak geliştirilmiş; rol tabanlı yönetim paneline, canlı bildirim sistemine ve modern okuyucu arayüzüne sahip tam kapsamlı bir haber portalı uygulamasıdır.

## Öne Çıkan Özellikler

### Okuyucu Ön Yüzü
- **Son Dakika Kayan Bant:** Son dakika işaretlenen haberlerin üst şeritte akıcı biçimde gösterilmesi.
- **Manşet Vitrini (Slider):** 1–5 numaralı hızlı geçiş butonlarına sahip öne çıkan haber vitrini.
- **En Çok Okunanlar & Kategori Vitrinleri:** Okunma sayısına göre sıralanan Top 5 listesi, son 8 haber ve kategori bazlı haber blokları.
- **Arama & Sayfalama:** Kategori filtreleme, anahtar kelime araması ve sayfalanmış listeleme.
- **Zengin Haber Detay Sayfası:**
  - Sayfa kaydırma ilerleme çubuğu ve tahmini okuma süresi hesabı
  - AJAX ile sayfa yenilemeden **Beğen** ve **Daha Sonra Oku (Kaydet)** işlemleri
  - Tek tıkla bağlantı kopyalama ve benzer haberler bölümü
  - Üyeler için AJAX destekli **yorum ekleme, kendi yorumunu düzenleme ve silme** (Admin tüm yorumları silebilir)
- **Üye Profili:** Profil fotoğrafı yükleme (uzantı ve boyut doğrulamalı), biyografi güncelleme, şifre değiştirme ve kaydedilen haberler listesi.
- **Tema Desteği:** Tüm sayfalarda `localStorage` ile kalıcı **Koyu / Açık (Dark / Light) Mod**.

### Yönetim Paneli (Admin & Editör)
- **Kontrol Paneli (Dashboard):** Özet KPI kartları ve temaya uyumlu **Chart.js** grafikleri (kategori dağılımı ve en çok okunan 5 haber).
- **Haber Yönetimi:** **Quill** zengin metin editörü, kapak görseli önizlemeli dosya yükleme, filtreleme ve AJAX switch'ler ile anında **Yayında / Manşet / Son Dakika** değiştirme.
- **Kategori Yönetimi:** Otomatik URL slug üretimi, Bootstrap renk etiketi önizlemesi, sıralama, bağlı haber korumalı silme ve AJAX aktif/pasif anahtarı.
- **Yorum Moderasyonu:** Durum filtreleme, AJAX onaylama/gizleme ve silme.
- **Yapılacaklar (ToDo) Yönetimi:** Öncelik seviyesi, son tarih, personele görev atama ve tamamlandığında canlı SignalR bildirimi.
- **Rol & Kullanıcı Yönetimi (Sadece Admin):** Özel rol ekleme/düzenleme/silme (temel sistem rolleri korumalı) ve kullanıcılara çoklu rol atama. Yetkisiz erişimlerde giriş döngüsü yerine doğrudan **403 Access Denied** sayfası açılır.

### Gerçek Zamanlı Özellikler (SignalR)
- **Anlık Ziyaretçi Sayacı:** Hem ön yüzde hem yönetim panelinde bağlı aktif kullanıcı sayısının canlı güncellenmesi.
- **Yönetici Bildirim Zili:** Yeni üye kaydı, yeni haber, yeni yorum ve ToDo durum değişikliklerinde Admin/Editör grubuna anlık toast ve zil bildirimi.
- **Canlı "Son Dakika" Yayını:** Yönetim panelinden gönderilen duyurunun açık tüm okuyucu pencerelerinde anında kırmızı canlı bant olarak belirmesi.

### Mimari ve Güvenlik
- **Identity Entegrasyonu:** `IdentityDbContext<AppUser, AppRole, string>` ile özelleştirilmiş kullanıcı ve rol tabloları; **5 hatalı denemede 5 dakika hesap kilitleme** ve özel cookie yapılandırması (`AccessDeniedPath = "/Account/AccessDenied"`).
- **Türkçe Yerelleştirme:** `TurkishIdentityErrorDescriber` ile tüm Identity hata mesajlarının Türkçe sunulması ve `tr-TR` kültür ayarı.
- **Repository Pattern:** Doğrudan sınıf tabanlı `GenericRepository<T>` ve özelleştirilmiş repository sınıfları (`NewsRepository`, `CategoryRepository`, `CommentRepository`, `ToDoRepository`, `BookmarkRepository`).
- **AutoMapper:** Entity–ViewModel dönüşümleri için `MapProfile` profili.
- **Güvenlik Önlemleri:** Formlarda ve AJAX isteklerinde `[ValidateAntiForgeryToken]` (`RequestVerificationToken` başlığı ile), dinamik DOM çıktılarında XSS koruması, güvenli yerel `returnUrl` kontrolü ve yüklenen görsellerde uzantı/boyut doğrulaması.
- **Veritabanı Tasarımı:** `OnModelCreating` üzerinde çoklu cascade path çakışmalarını önleyen Fluent API ilişkileri (`Restrict`, `Cascade`, `SetNull`) ve kullanıcı–haber bazında tekil `Bookmark` indeksi.

## Kullanılan Teknolojiler

| Katman | Teknoloji / Kütüphane |
| --- | --- |
| Backend | ASP.NET Core MVC (.NET 8) |
| ORM & Veritabanı | Entity Framework Core 8 (Code-First) · Microsoft SQL Server |
| Kimlik Doğrulama | ASP.NET Core Identity |
| Nesne Eşleme | AutoMapper 13.0.1 |
| Gerçek Zamanlı İletişim | ASP.NET Core SignalR |
| Arayüz | Bootstrap 5.3.3 · Bootstrap Icons 1.11.3 |
| Grafik & Editör | Chart.js 4.4.1 · Quill 1.3.7 |

## Proje Yapısı

```text
HaberPortali/
├── Controllers/       # Home, Account, Admin, News, Category, Comment, ToDo, Role
├── Data/              # AppDbContext (IdentityDbContext + Fluent API ilişkileri)
├── Hubs/              # NewsHub (SignalR canlı sayaç, bildirim, son dakika yayını)
├── Localization/      # TurkishIdentityErrorDescriber
├── Mapping/           # AutoMapper MapProfile
├── Migrations/        # EF Core Code-First migration dosyaları
├── Models/
│   ├── Entities/      # AppUser, AppRole, Category, News, Comment, Bookmark, ToDo
│   └── ViewModels/    # Form ve görünüm modelleri
├── Repositories/      # GenericRepository<T> ve tabloya özel repository sınıfları
├── SeedData/          # DbInitializer (roller, demo hesaplar, 6 kategori, 12 haber, SVG kapaklar)
└── Views/             # Razor görünümleri (_Layout, _AdminLayout ve modül ekranları)
```

## Kurulum ve Çalıştırma

1. Projeyi bilgisayarınıza klonlayın ve **`HaberPortali.sln`** dosyasını Visual Studio ile açın.
2. **`appsettings.json`** içindeki `DefaultConnection` bağlantı cümlesini kendi SQL Server / LocalDB ortamınıza göre kontrol edin (varsayılan veritabanı adı: **`HaberPortaliFinalDb`**).
3. Projeyi başlatın (**F5** veya **IIS Express / https** profili).
   - Uygulama ilk açılışta `DbInitializer.SeedAsync` üzerinden bekleyen migration'ları otomatik uygular.
   - 3 rol, 3 demo kullanıcı, 6 kategori, kapak SVG görselleriyle birlikte **12 örnek haber**, örnek yorumlar, kaydedilenler ve **4 ToDo görevi** otomatik oluşturulur.
4. İsterseniz Visual Studio **Paket Yöneticisi Konsolu** üzerinden `Update-Database` komutunu da elle çalıştırabilirsiniz.

## Hazır Demo Hesaplar

Giriş ekranındaki (`/Account/Login`) hızlı doldurma butonlarını veya aşağıdaki bilgileri kullanabilirsiniz:

| Rol | E-posta | Şifre | Yetki Özeti |
| --- | --- | --- | --- |
| **Admin** | `admin@haberportali.com` | `Admin123!` | Tüm yönetim paneli, rol ve kullanıcı yetkileri |
| **Editör** | `editor@haberportali.com` | `Editor123!` | Haber, kategori, yorum ve ToDo yönetimi (Rol yönetimine erişemez → 403) |
| **Üye** | `uye@haberportali.com` | `Uye123!` | Beğeni, kaydetme, profil ve kendi yorumunu ekleme/düzenleme/silme |

> Not: `appsettings.json` şifre kuralları ve hesap kilitleme politikası `Program.cs` üzerinde yapılandırılmıştır (en az 6 karakter, büyük harf, küçük harf ve rakam zorunlu).

## Geliştirici

**Bahri Mert İnceboy**
Akdeniz Üniversitesi — Bilgisayar Programcılığı
