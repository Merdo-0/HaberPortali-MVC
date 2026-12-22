using System.Security;
using System.Text;
using HaberPortali.Data;
using HaberPortali.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HaberPortali.SeedData
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var services = scope.ServiceProvider;

            var context = services.GetRequiredService<AppDbContext>();
            var userManager = services.GetRequiredService<UserManager<AppUser>>();
            var roleManager = services.GetRequiredService<RoleManager<AppRole>>();
            var env = services.GetRequiredService<IWebHostEnvironment>();

            // Bekleyen Migration varsa uygula (GitHub'dan indirilince veritabanı otomatik kurulur)
            await context.Database.MigrateAsync();

            // 1. ROLLER
            var roles = new (string Name, string Description)[]
            {
                ("Admin", "Tüm sistem, kullanıcı, rol ve içerik yetkisine sahip yönetici."),
                ("Editor", "Haber, kategori, yorum ve yapılacaklar listesini yöneten editör."),
                ("Uye", "Haber okuyabilen, yorum yapabilen, beğeni ve kaydetme kullanabilen üye.")
            };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role.Name))
                {
                    await roleManager.CreateAsync(new AppRole
                    {
                        Name = role.Name,
                        Description = role.Description
                    });
                }
            }

            // 2. DEMO KULLANICILAR
            var adminUser = await EnsureUserAsync(
                userManager,
                email: "admin@haberportali.com",
                fullName: "Sistem Yöneticisi",
                bio: "Haber portalı baş yöneticisi ve yayın koordinatörü.",
                password: "Admin123!",
                roleName: "Admin");

            var editorUser = await EnsureUserAsync(
                userManager,
                email: "editor@haberportali.com",
                fullName: "Zeynep Kaya",
                bio: "Teknoloji ve ekonomi masası kıdemli editörü.",
                password: "Editor123!",
                roleName: "Editor");

            var memberUser = await EnsureUserAsync(
                userManager,
                email: "uye@haberportali.com",
                fullName: "Ahmet Yılmaz",
                bio: "Teknoloji ve spor haberlerini yakından takip eden okuyucu.",
                password: "Uye123!",
                roleName: "Uye");

            // 3. KATEGORİLER
            if (!await context.Categories.AnyAsync())
            {
                var categories = new List<Category>
                {
                    new() { Name = "Gündem", Slug = "gundem", Description = "Türkiye ve dünyadan öne çıkan gelişmeler.", ColorClass = "bg-danger", DisplayOrder = 1, IsActive = true },
                    new() { Name = "Teknoloji", Slug = "teknoloji", Description = "Yapay zeka, yazılım, donanım ve bilim haberleri.", ColorClass = "bg-primary", DisplayOrder = 2, IsActive = true },
                    new() { Name = "Ekonomi", Slug = "ekonomi", Description = "Piyasalar, finans, girişimcilik ve iş dünyası.", ColorClass = "bg-success", DisplayOrder = 3, IsActive = true },
                    new() { Name = "Spor", Slug = "spor", Description = "Futbol, basketbol ve tüm branşlardan son skorlar.", ColorClass = "bg-warning text-dark", DisplayOrder = 4, IsActive = true },
                    new() { Name = "Kültür Sanat", Slug = "kultur-sanat", Description = "Sinema, edebiyat, konser ve sergi rehberi.", ColorClass = "bg-info text-dark", DisplayOrder = 5, IsActive = true },
                    new() { Name = "Sağlık", Slug = "saglik", Description = "Sağlıklı yaşam, beslenme ve tıp dünyası.", ColorClass = "bg-secondary", DisplayOrder = 6, IsActive = true }
                };

                await context.Categories.AddRangeAsync(categories);
                await context.SaveChangesAsync();
            }

            // 4. ÖRNEK HABERLER VE OTOMATİK KAPAK GÖRSELLERİ
            var categoryDict = await context.Categories.ToDictionaryAsync(c => c.Slug!, c => c.Id);

            if (!await context.News.AnyAsync() && adminUser != null && editorUser != null)
            {
                var webRoot = env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot");
                var imageFolder = Path.Combine(webRoot, "images", "news");
                Directory.CreateDirectory(imageFolder);

                var seedItems = GetSeedNews(categoryDict, adminUser.Id, editorUser.Id);
                var now = DateTime.Now;

                for (int i = 0; i < seedItems.Count; i++)
                {
                    var item = seedItems[i];
                    var fileName = $"haber-{i + 1}.svg";
                    var fullPath = Path.Combine(imageFolder, fileName);

                    if (!File.Exists(fullPath))
                    {
                        var svg = BuildCoverSvg(item.CategoryLabel, item.News.Title, item.ColorA, item.ColorB);
                        await File.WriteAllTextAsync(fullPath, svg, Encoding.UTF8);
                    }

                    item.News.ImageUrl = $"/images/news/{fileName}";
                    item.News.CreatedAt = now.AddHours(-(i * 5 + 1));
                    await context.News.AddAsync(item.News);
                }

                await context.SaveChangesAsync();
            }

            // 5. ÖRNEK YORUMLAR
            if (!await context.Comments.AnyAsync() && memberUser != null && editorUser != null)
            {
                var firstNews = await context.News.OrderBy(n => n.Id).Take(3).ToListAsync();
                if (firstNews.Count >= 2)
                {
                    await context.Comments.AddRangeAsync(
                        new Comment
                        {
                            NewsId = firstNews[0].Id,
                            UserId = memberUser.Id,
                            Content = "Çok net ve bilgilendirici bir haber olmuş, gelişmeleri yakından takip ediyorum.",
                            IsApproved = true,
                            CreatedAt = DateTime.Now.AddHours(-3)
                        },
                        new Comment
                        {
                            NewsId = firstNews[0].Id,
                            UserId = editorUser.Id,
                            Content = "Teşekkürler, yeni veriler açıklandıkça bu içeriği güncellemeye devam edeceğiz.",
                            IsApproved = true,
                            CreatedAt = DateTime.Now.AddHours(-2)
                        },
                        new Comment
                        {
                            NewsId = firstNews[1].Id,
                            UserId = memberUser.Id,
                            Content = "Özellikle yerel ekosistem açısından oldukça önemli bir adım gibi görünüyor.",
                            IsApproved = true,
                            CreatedAt = DateTime.Now.AddHours(-1)
                        }
                    );
                    await context.SaveChangesAsync();
                }
            }

            // 6. ÖRNEK KAYDEDİLENLER (Üye profili boş durmasın)
            if (!await context.Bookmarks.AnyAsync() && memberUser != null)
            {
                var topNews = await context.News.OrderByDescending(n => n.ViewCount).Take(2).ToListAsync();
                foreach (var n in topNews)
                {
                    await context.Bookmarks.AddAsync(new Bookmark
                    {
                        NewsId = n.Id,
                        UserId = memberUser.Id,
                        CreatedAt = DateTime.Now.AddHours(-1)
                    });
                }
                await context.SaveChangesAsync();
            }

            // 7. ÖRNEK YAPILACAKLAR (ToDo)
            if (!await context.ToDos.AnyAsync() && adminUser != null && editorUser != null)
            {
                await context.ToDos.AddRangeAsync(
                    new ToDo
                    {
                        Title = "Akşam bülteni için manşet sırasını kontrol et",
                        Description = "Öne çıkan 5 haberin özet ve kapak görsellerini yayından önce gözden geçir.",
                        Priority = "Yüksek",
                        IsCompleted = false,
                        DueDate = DateTime.Today.AddDays(1),
                        UserId = editorUser.Id
                    },
                    new ToDo
                    {
                        Title = "Teknoloji dosyası röportaj metnini yayına al",
                        Description = "Siber güvenlik uzmanı ile yapılan kısa söyleşiyi düzenleyip taslaktan yayına taşı.",
                        Priority = "Orta",
                        IsCompleted = false,
                        DueDate = DateTime.Today.AddDays(2),
                        UserId = adminUser.Id
                    },
                    new ToDo
                    {
                        Title = "Okuyucu yorumlarını moderasyondan geçir",
                        Description = "Hafta sonu gelen yeni yorumları incele ve gerekiyorsa onayla/gizle.",
                        Priority = "Orta",
                        IsCompleted = false,
                        DueDate = DateTime.Today.AddDays(3),
                        UserId = editorUser.Id
                    },
                    new ToDo
                    {
                        Title = "Kategori sıralamasını ve renk etiketlerini güncelle",
                        Description = "Ana sayfa üst menüsündeki kategori sırası kontrol edildi.",
                        Priority = "Düşük",
                        IsCompleted = true,
                        DueDate = DateTime.Today.AddDays(-1),
                        UserId = adminUser.Id
                    }
                );
                await context.SaveChangesAsync();
            }
        }

        private static async Task<AppUser?> EnsureUserAsync(
            UserManager<AppUser> userManager,
            string email,
            string fullName,
            string bio,
            string password,
            string roleName)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user == null)
            {
                user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FullName = fullName,
                    Bio = bio,
                    CreatedAt = DateTime.Now
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                    return null;
            }

            if (!await userManager.IsInRoleAsync(user, roleName))
            {
                await userManager.AddToRoleAsync(user, roleName);
            }

            return user;
        }

        private static List<(News News, string CategoryLabel, string ColorA, string ColorB)> GetSeedNews(
            Dictionary<string, int> cat, string adminId, string editorId)
        {
            return new List<(News, string, string, string)>
            {
                // GÜNDEM
                (new News
                {
                    Title = "Büyükşehirlerde Yeni Akıllı Ulaşım ve Elektrikli Otobüs Dönemi Başlıyor",
                    Summary = "Belediyelerin yeni dönem ulaşım planı kapsamında elektrikli filo ve anlık trafik yönlendirme sistemleri 2027 başında devreye alınıyor.",
                    Content = "<p>Ulaşım altyapısında karbon salımını azaltmak ve yoğun saatlerdeki bekleme sürelerini kısaltmak amacıyla hazırlanan yeni akıllı ulaşım paketi açıklandı.</p><h5>Neler Değişecek?</h5><ul><li>Yüksek kapasiteli elektrikli otobüs hatları yaygınlaşacak.</li><li>Kavşaklardaki yapay zeka destekli sinyaller trafik yoğunluğuna göre anlık ayarlanacak.</li><li>Mobil uygulama üzerinden durak doluluk oranları canlı izlenebilecek.</li></ul><p>Yetkililer, ilk etapta pilot koridorlarda denemelerin başarıyla tamamlandığını ve yıl sonunda tam kapasiteye geçilmesinin hedeflendiğini belirtti.</p>",
                    CategoryId = cat["gundem"], UserId = adminId, IsPublished = true, IsFeatured = true, IsBreaking = true, ViewCount = 1420, LikeCount = 96
                }, "GÜNDEM", "#991b1b", "#ef4444"),

                (new News
                {
                    Title = "Üniversite Kampüslerinde Yeşil Enerji ve Açık Kütüphane Saatleri Genişletiliyor",
                    Summary = "Yeni akademik dönemle birlikte güneş enerjisi panelleri kurulan kampüs kütüphaneleri sınav haftalarında 24 saat kesintisiz hizmet verecek.",
                    Content = "<p>Yükseköğretim kurumlarının sürdürülebilirlik hedefleri doğrultusunda birçok üniversitede çatı tipi güneş enerjisi santralleri devreye alındı.</p><p>Elde edilen tasarrufun bir kısmı öğrenci yaşam alanları ve gece açık kütüphane hizmetlerinin artırılmasına aktarılıyor. Öğrenci temsilcileri kararın özellikle vize ve final dönemlerinde büyük kolaylık sağlayacağını ifade etti.</p>",
                    CategoryId = cat["gundem"], UserId = editorId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 685, LikeCount = 41
                }, "GÜNDEM", "#7f1d1d", "#dc2626"),

                // TEKNOLOJİ
                (new News
                {
                    Title = "Yerli Yapay Zeka Destekli Siber Güvenlik Platformu Açık Kaynak Olarak Paylaşıldı",
                    Summary = "Ağ trafiğindeki olağandışı hareketleri saniyeler içinde yakalayan yeni analiz aracı geliştiricilerin ve üniversitelerin kullanımına açıldı.",
                    Content = "<p>Yazılım geliştiricilerin ve güvenlik araştırmacılarının ortak çalışmasıyla geliştirilen yeni nesil tehdit algılama aracı açık kaynak lisansı altında yayımlandı.</p><h5>Öne Çıkan Özellikler</h5><ul><li>Düşük donanım tüketimi ile yerel sunucularda çalışabilme.</li><li>Şüpheli giriş denemelerini gerçek zamanlı raporlama ve engelleme.</li><li>Eğitim kurumları için hazır laboratuvar senaryoları.</li></ul><p>Proje ekibi, özellikle küçük ve orta ölçekli işletmelerin güvenliğini artırmayı hedeflediklerini vurguladı.</p>",
                    CategoryId = cat["teknoloji"], UserId = editorUserOrFallback(editorId, adminId), IsPublished = true, IsFeatured = true, IsBreaking = true, ViewCount = 2180, LikeCount = 178
                }, "TEKNOLOJİ", "#1e3a8a", "#2563eb"),

                (new News
                {
                    Title = "Yeni Nesil Dizüstü Bilgisayarlarda Pil Ömrü ve Verimlilik Rekorları Kırılıyor",
                    Summary = "Düşük güç tüketimli işlemci mimarileri sayesinde ince kasalı bilgisayarlarda tek şarjla 18 saate varan aktif kullanım artık standartlaşıyor.",
                    Content = "<p>Bu yıl piyasaya çıkan yeni nesil mobil işlemciler, yüksek performans ile uzun pil ömrünü aynı kasada buluşturuyor.</p><p>Bağımsız test sonuçlarına göre özellikle yazılım geliştirme, ofis işleri ve çoklu medya kullanımında fan sesi hissedilmeden tüm günü şarj aleti taşımadan tamamlamak mümkün hale geldi.</p>",
                    CategoryId = cat["teknoloji"], UserId = editorId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 940, LikeCount = 73
                }, "TEKNOLOJİ", "#1d4ed8", "#0ea5e9"),

                // EKONOMİ
                (new News
                {
                    Title = "Teknoloji İhracatı Son Çeyrekte Yüzde 14 Büyüyerek Yeni Rekor Kırdı",
                    Summary = "Yazılım hizmetleri, oyun stüdyoları ve bulut çözümlerindeki dış satış artışı toplam hizmet ihracatını yukarı taşıdı.",
                    Content = "<p>Açıklanan son dış ticaret verilerine göre teknoloji ve yazılım odaklı hizmet ihracatı geçen yılın aynı dönemine kıyasla yüzde 14 oranında artış gösterdi.</p><p>Özellikle Avrupa ve Uzak Doğu pazarlarına yapılan mobil uygulama, kurumsal yazılım ve dijital tasarım satışlarının büyümeye en yüksek katkıyı sunduğu kaydedildi.</p>",
                    CategoryId = cat["ekonomi"], UserId = adminId, IsPublished = true, IsFeatured = true, IsBreaking = false, ViewCount = 1190, LikeCount = 64
                }, "EKONOMİ", "#065f46", "#10b981"),

                (new News
                {
                    Title = "Genç Girişimcilere Yönelik Yeni Mikro Destek ve Ofis Programı Duyuruldu",
                    Summary = "Üniversite öğrencileri ve yeni mezunların erken aşama ürün prototipleri için geri ödemesiz çalışma alanı ve mentorluk desteği verilecek.",
                    Content = "<p>Erken aşamadaki teknoloji girişimlerinin ilk ürünlerini daha hızlı test edebilmesi amacıyla yeni bir destek paketi devreye alındı.</p><ul><li>İlk 12 ay ücretsiz ortak çalışma ofisi kullanımı.</li><li>Sektör profesyonelleriyle haftalık teknik ve pazarlama mentorluğu.</li><li>Bulut sunucu ve yazılım araçları için özel kullanım kredileri.</li></ul>",
                    CategoryId = cat["ekonomi"], UserId = editorId, IsPublished = true, IsFeatured = false, IsBreaking = true, ViewCount = 810, LikeCount = 58
                }, "EKONOMİ", "#047857", "#34d399"),

                // SPOR
                (new News
                {
                    Title = "Avrupa Kupalarında Kritik Hafta: Temsilcilerimiz Çeyrek Final Mücadelesinde",
                    Summary = "Sahaya çıkacak temsilcilerimizde teknik ekipler son taktik çalışmalarını tamamlarken taraftarlar biletleri dakikalar içinde tüketti.",
                    Content = "<p>Avrupa arenasında yoğun maç takvimi devam ediyor. Temsilcilerimiz, zorlu deplasman ve iç saha karşılaşmaları öncesinde son antrenmanlarını kapalı kapılar ardında gerçekleştirdi.</p><p>Teknik heyetler yüksek tempo ve savunma disiplininin belirleyici olacağını belirtirken, tribünlerde tam doluluk bekleniyor.</p>",
                    CategoryId = cat["spor"], UserId = adminId, IsPublished = true, IsFeatured = true, IsBreaking = true, ViewCount = 1860, LikeCount = 142
                }, "SPOR", "#b45309", "#f59e0b"),

                (new News
                {
                    Title = "Basketbol Ligi'nde Genç Yetenekler Sezona Damga Vurmaya Devam Ediyor",
                    Summary = "Altyapıdan yükselen oyuncuların artan süreleri ve kritik maçlardaki performansları ligdeki rekabet seviyesini yukarı çekti.",
                    Content = "<p>Bu sezon pek çok kulüp, genç oyunculara rotasyonda daha cesur biçimde şans veriyor. İstatistikler, 21 yaş altı oyuncuların aldığı ortalama sürelerde son beş yılın en yüksek seviyesine ulaşıldığını gösteriyor.</p>",
                    CategoryId = cat["spor"], UserId = editorId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 720, LikeCount = 49
                }, "SPOR", "#92400e", "#eab308"),

                // KÜLTÜR SANAT
                (new News
                {
                    Title = "Kış Sinema Günleri Başlıyor: 40'tan Fazla Bağımsız Film İzleyiciyle Buluşacak",
                    Summary = "Yerli ve yabancı yönetmenlerin ödüllü yapımlarını bir araya getiren festivalde söyleşi ve atölye programları da yer alıyor.",
                    Content = "<p>Sinema tutkunlarının merakla beklediği Kış Sinema Günleri bu hafta kapılarını açıyor. Program kapsamında kısa film seçkileri, belgeseller ve yönetmen katılımlı özel gösterimler düzenlenecek.</p><p>Öğrenciler için gün içi seansların indirimli olarak sunulacağı açıklandı.</p>",
                    CategoryId = cat["kultur-sanat"], UserId = editorId, IsPublished = true, IsFeatured = true, IsBreaking = false, ViewCount = 540, LikeCount = 37
                }, "KÜLTÜR SANAT", "#0e7490", "#06b6d4"),

                (new News
                {
                    Title = "Dijital Arşiv Projesi ile Tarihi El Yazmaları Herkesin Erişimine Açılıyor",
                    Summary = "Yüksek çözünürlüklü taramalar sayesinde yüzyıllık kitap ve haritalar çevrim içi olarak ücretsiz incelenebilecek.",
                    Content = "<p>Kültürel mirasın korunması ve araştırmacıların işinin kolaylaştırılması amacıyla yürütülen dijitalleştirme çalışmasında 50 bin esere ulaşıldı. Kullanıcılar anahtar kelime ve dönem filtreleriyle koleksiyonda arama yapabiliyor.</p>",
                    CategoryId = cat["kultur-sanat"], UserId = adminId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 460, LikeCount = 32
                }, "KÜLTÜR SANAT", "#155e75", "#22d3ee"),

                // SAĞLIK
                (new News
                {
                    Title = "Düzenli Yürüyüş ve Uyku Disiplini Bağışıklık Sistemini Nasıl Güçlendiriyor?",
                    Summary = "Uzmanlar, haftada en az 150 dakikalık tempolu yürüyüşün hem metabolik sağlık hem de odaklanma kapasitesi üzerinde belirgin etkisi olduğunu vurguluyor.",
                    Content = "<p>Yoğun çalışma veya ders temposunda ihmal edilen günlük hareket ve kaliteli uyku, uzun vadede enerji düzeyinin en büyük belirleyicileri arasında yer alıyor.</p><h5>Basit Günlük Öneriler</h5><ul><li>Ekran ışığını yatmadan en az 45 dakika önce azaltın.</li><li>Gün içinde kısa 15 dakikalık tempolu yürüyüş molaları verin.</li><li>Su tüketimini gün geneline dengeli biçimde yayın.</li></ul>",
                    CategoryId = cat["saglik"], UserId = adminId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 1030, LikeCount = 88
                }, "SAĞLIK", "#334155", "#64748b"),

                (new News
                {
                    Title = "Masa Başı Çalışanlarda Boyun ve Bel Sağlığı İçin 5 Dakikalık Ergonomi Rehberi",
                    Summary = "Ekran yüksekliği, oturma açısı ve saat başı yapılan kısa esneme hareketleriyle kronik ağrıların önüne geçmek mümkün.",
                    Content = "<p>Gün boyu bilgisayar başında çalışanlar ve öğrenciler için doğru monitör konumu ile bel desteği büyük önem taşıyor. Fizyoterapistler, her 50 dakikada bir ayağa kalkıp omuz ve sırt germe hareketi yapılmasını öneriyor.</p>",
                    CategoryId = cat["saglik"], UserId = editorId, IsPublished = true, IsFeatured = false, IsBreaking = false, ViewCount = 795, LikeCount = 61
                }, "SAĞLIK", "#1e293b", "#475569")
            };
        }

        private static string editorUserOrFallback(string editorId, string adminId)
            => string.IsNullOrWhiteSpace(editorId) ? adminId : editorId;

        private static string BuildCoverSvg(string category, string title, string colorA, string colorB)
        {
            var lines = WrapText(title, 30, 3);
            var safeCategory = SecurityElement.Escape(category) ?? string.Empty;

            var lineSvg = new StringBuilder();
            int startY = lines.Count == 1 ? 375 : lines.Count == 2 ? 345 : 315;
            foreach (var line in lines)
            {
                var safeLine = SecurityElement.Escape(line) ?? string.Empty;
                lineSvg.AppendLine($"""  <text x="80" y="{startY}" fill="#ffffff" font-family="Segoe UI, Arial, sans-serif" font-size="48" font-weight="700">{safeLine}</text>""");
                startY += 62;
            }

            return $$"""
            <svg xmlns="http://www.w3.org/2000/svg" width="1200" height="675" viewBox="0 0 1200 675">
              <defs>
                <linearGradient id="bg" x1="0%" y1="0%" x2="100%" y2="100%">
                  <stop offset="0%" stop-color="{{colorA}}" />
                  <stop offset="100%" stop-color="{{colorB}}" />
                </linearGradient>
              </defs>
              <rect width="1200" height="675" fill="url(#bg)" />
              <circle cx="1080" cy="120" r="240" fill="#ffffff" fill-opacity="0.08" />
              <circle cx="960" cy="600" r="180" fill="#000000" fill-opacity="0.14" />
              <rect x="80" y="190" width="210" height="46" rx="8" fill="#ffffff" fill-opacity="0.22" />
              <text x="185" y="221" text-anchor="middle" fill="#ffffff" font-family="Segoe UI, Arial, sans-serif" font-size="22" font-weight="700" letter-spacing="1.5">{{safeCategory}}</text>
            {{lineSvg}}
              <line x1="80" y1="540" x2="220" y2="540" stroke="#ffffff" stroke-opacity="0.65" stroke-width="4" />
              <text x="80" y="590" fill="#ffffff" fill-opacity="0.82" font-family="Segoe UI, Arial, sans-serif" font-size="22" font-weight="600">HABER PORTALI</text>
            </svg>
            """;
        }

        private static List<string> WrapText(string text, int maxCharsPerLine, int maxLines)
        {
            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var lines = new List<string>();
            var current = new StringBuilder();

            foreach (var word in words)
            {
                if (current.Length > 0 && current.Length + word.Length + 1 > maxCharsPerLine)
                {
                    lines.Add(current.ToString());
                    current.Clear();

                    if (lines.Count == maxLines - 1)
                    {
                        var remaining = string.Join(' ', words.SkipWhile(_ => false));
                        // Son satırı güvenli şekilde kısalt
                        current.Append(word);
                        continue;
                    }
                }

                if (lines.Count == maxLines)
                    break;

                if (current.Length > 0) current.Append(' ');
                current.Append(word);
            }

            if (current.Length > 0 && lines.Count < maxLines)
            {
                var last = current.ToString();
                if (last.Length > maxCharsPerLine + 6)
                    last = last[..(maxCharsPerLine + 3)] + "...";
                lines.Add(last);
            }

            return lines;
        }
    }
}