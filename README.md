# CoHome

**CoHome**, öğrenci evlerinde birlikte yaşayan arkadaşların giderlerini, ev işlerini, stoklarını ve iletişimini tek yerde yönetmesini sağlayan bir **Windows Forms masaüstü uygulamasıdır**. Nesne Yönelimli Programlama dersi dönem projesi olarak geliştirilmektedir.

Evdeki herkes kendi hesabıyla giriş yapar. İki rol vardır: **ev yöneticisi** ve **sakin**.

## Özellikler

| Özellik | Durum |
|---|---|
| Kayıt ve giriş (BCrypt ile şifre özeti, davet koduyla eve katılma) | Hazır |
| Ev, oda ve sakin yönetimi | Hazır |
| Ortak giderler ve bölüştürme (eşit, yüzdelik, kalem bazlı) | Hazır |
| Sakinler arası transfer ve onay | Hazır |
| Görev çizelgesi, müsaitlik, alışveriş listesi ve stok | Hazır |
| Duyuru, arıza ve şikayet | Hazır |
| Ev Uyum Skoru | Hazır |
| Borç sadeleştirme algoritması | Hazır |
| Fiş fotoğrafından gider oluşturma (yapay zeka) | Hazır |
| Yapay zeka arabulucu | Hazır |
| Akıllı görev dağıtımı (müsaitliğe göre) | Hazır |
| Ana sayfa özeti (bakiye, yaklaşan görevler, stok, duyurular) | Hazır |
| Aylık PDF ev raporu (yapay zeka yorumuyla) | Hazır |

## Kullanılan teknolojiler

- Visual Studio 2026, C#, .NET 10, Windows Forms
- DevExpress WinForms (arayüzün görünümü; şu an standart Windows Forms bileşenleriyle çalışıyor)
- SQL Server LocalDB + Entity Framework Core 10 (Code First, migration)
- Google Gemini / OpenAI API (HttpClient ile)
- QuestPDF (aylık raporun PDF çıktısı, Community lisansı)
- xUnit (birim testleri)

## Proje yapısı

Çözüm katmanlı mimariyle 6 projeden oluşur. Bağımlılıklar yalnızca yukarıdan aşağıya doğrudur.

```
CoHome.slnx
├── src/
│   ├── CoHome.Entities     Varlık sınıfları, enum'lar, BaseEntity
│   ├── CoHome.DataAccess   AppDbContext, tablo ayarları, migration'lar, örnek veri
│   ├── CoHome.Business     İş kuralları, servisler, algoritmalar
│   ├── CoHome.AI           Yapay zeka istemcileri ve servisleri
│   └── CoHome.WinUI        Windows Forms arayüzü (başlangıç projesi)
└── tests/
    └── CoHome.Tests        xUnit birim testleri
```

## Veritabanı

Veritabanı 17 tablodan oluşur: `Houses`, `Rooms`, `Users`, `Availabilities`, `ExpenseCategories`, `Expenses`, `ExpenseItems`, `ExpenseShares`, `Receipts`, `Payments`, `TaskTemplates`, `TaskAssignments`, `InventoryItems`, `ShoppingItems`, `Posts`, `MediationResults`, `HarmonyScores`.

Öne çıkan noktalar:

- `ExpenseShares`, `Expenses` ile `Users` arasındaki çoka-çok ilişkinin ara tablosudur.
- Duyuru, arıza ve şikayet `Post` soyut sınıfından türer ve tek `Posts` tablosunda tutulur (Table-Per-Hierarchy).
- Para alanları `decimal(18,2)`, enum'lar okunabilir olsun diye metin olarak saklanır.
- Varsayılan silme davranışı `Restrict`: sakin silinmez, `IsActive = false` yapılır.

## İş katmanı (CoHome.Business)

Arayüz veritabanına doğrudan erişmez; her işlem bir servis üzerinden yapılır. Servisler girilen veriyi doğrular, yetkiyi kontrol eder ve hata durumunda anlaşılır Türkçe mesajlı özel hatalar fırlatır.

| Sınıf | Görevi |
|---|---|
| `AuthService` | Kayıt (yeni ev kurma ya da davet koduyla katılma), giriş, şifre değiştirme |
| `HouseService` | Ev bilgileri, davet kodu yenileme, oda ekleme/silme, sakini odaya yerleştirme, rol değiştirme, pasife alma |
| `ExpenseService` | Gider ekleme, listeleme, silme ve gider kategorileri |
| `PaymentService` | Transfer kaydı, alıcının onayı, onaylanmamış transferi iptal |
| `BalanceService` | Net bakiyeler ve borç sadeleştirme önerisi |
| `HarmonyScoreService` | Aylık Ev Uyum Skorunu hesaplayıp kaydetme |
| `TaskService` | Görev tanımları, atamalar, tamamlama, müsaitlik, haftalık akıllı dağıtım |
| `InventoryService` | Stok, azalan ürünler, alışveriş listesi |
| `PostService` | Duyuru, arıza ve şikayet; durum takibi |
| `ReceiptService` | Fiş fotoğrafını okutma, onaylayınca kalem bazlı gider ve stok güncelleme |
| `MediationService` | Şikayet için arabulucuya sorma ve öneriyi tek tıkla uygulama |
| `DashboardService` | Ana sayfa özeti: bakiyem, bana gelen/benden çıkacak ödemeler, yaklaşan ve geciken görevlerim, azalan stok, son gönderiler, son skorum |
| `ReportService` | Aylık rapor verisi: kategori dağılımı, kişi bazında ödeme/pay/ay sonu bakiyesi, görev performansı, skorlar, borç sadeleştirme, yapay zeka yorumu |

Kullanılan yapılar:

- **Repository ve Unit of Work:** `IRepository<T>` tüm tablolar için tek bir generic sınıfla uygulanır. `UnitOfWork` bir işlemdeki değişiklikleri tek seferde kaydeder.
- **Strategy deseni:** `ISplitStrategy` arayüzünü uygulayan `EqualSplit`, `PercentageSplit` ve `ItemizedSplit` sınıfları. Gider servisi hangi yöntem seçilirse seçilsin aynı `Calculate()` metodunu çağırır. Kuruş yuvarlaması, payların toplamı her zaman gider tutarına eşit olacak şekilde yapılır.
- **Özel hata sınıfları:** `CoHomeException` tabanından türeyen `ValidationException`, `AuthorizationException` ve `NotFoundException`.
- **Servis kapsamı (`ServiceFactory`, `ServiceScope`):** Uygulamanın tek kurulum noktası. Ekranlar her işlem için `CreateScope()` ile yeni bir kapsam açar; kapsamın içinde tek bir `DbContext` vardır ve işlem bitince kapatılır. Servisler ilk kullanıldıklarında oluşturulur. Giriş yapan kullanıcı `UserSession` içinde tutulur.
- **Rapor ve görünüm ayrımı:** `ReportService` yalnızca veriyi (`MonthlyReport`) hazırlar. PDF'e çevirme işi `IReportExporter` arayüzünü uygulayan `PdfReportExporter` sınıfındadır; başka bir biçim (ör. Excel) eklemek için yeni bir sınıf yazmak yeterlidir.
- **Yetki kuralları:** Oda ve sakin işlemlerini yalnızca ev yöneticisi yapar. Sakin yalnızca kendi ödediği gideri girip silebilir. Evde her zaman en az bir yönetici kalır. Hiçbir kullanıcı başka evin verisine erişemez.

## Algoritmalar

**Borç sadeleştirme (`DebtSimplifier`).** Her sakinin net bakiyesi hesaplanır: ödediği giderler − kendi payları + gönderdiği transferler − aldığı transferler. Alacaklılar ve borçlular iki öncelik kuyruğuna (`PriorityQueue`) konur. En büyük borçlu en büyük alacaklıya ikisinin küçüğü kadar öder, sıfırlanan taraf çıkar, diğeri kalan tutarla geri girer. Sonuç en fazla n − 1 transferdir. Kesin en az transfer sayısını bulmak genel durumda NP-zor olduğu için bu açgözlü yöntem seçilmiştir.

**Ev Uyum Skoru (`HarmonyScoreCalculator`).** Her sakin için aylık 100 üzerinden hesaplanır: `100 × (0,4 × Ödeme + 0,4 × Görev + 0,2 × Stok)`. Bileşenler `IScoreComponent` arayüzünü uygulayan ayrı sınıflardır:

- Ödeme: 7 günden eski borcu yoksa 1, varsa `1 − eski borç / aylık pay` (en az 0).
- Görev: `(zamanında tamamlanan puan + 0,5 × geç tamamlanan puan) / atanan puan`. Görev puanı `zorluk × süre / 15 dk`.
- Stok: alışveriş listesinden satın aldığı ürün sayısı / kişi başı adil pay (en fazla 1).

**Adil görev dağıtımı (`LoadBalancedDistribution`).** Haftanın görevleri puanı büyükten küçüğe sıralanır. Her görev, o gün müsait olan (sınav haftası ya da seyahatte olmayan) en düşük yüklü sakine verilir. Yük, son 4 haftada tamamlanan puanların ağırlıklı toplamıdır (1 / 0,75 / 0,5 / 0,25). Aynı görev aynı kişiye üç hafta üst üste verilmez. Karşılaştırma için `RoundRobinDistribution` (sırayla dağıtım) da vardır; ikisi de `ITaskDistributionStrategy` arayüzünü uygular.

## Yapay zeka (CoHome.AI)

Yapay zekanın kullanıldığı her yerde son kararı kullanıcı verir. Para ve adalet gerektiren hesaplar yukarıdaki klasik algoritmalarla yapılır.

- **Fiş okuma:** Fiş fotoğrafı görsel okuyabilen modele gönderilir. Model mağaza, tarih, toplam ve kalemleri (ortak mı kişisel mi önerisiyle) JSON olarak döndürür. Kalemler toplamı fiş toplamından 1 TL'den fazla saparsa uyarı verilir.
- **Aylık rapor yorumu:** Raporun sayıları (kategori toplamları, kişi bazında ödeme, görev ve skor) anonim olarak modele verilir; model ayın kısa bir özetini ve tek bir öneri yazar. Yapay zekaya ulaşılamazsa rapor yorumsuz oluşturulur.
- **Arabulucu:** Şikayet metni ve son 30 günün görev sayıları modele verilir. İsimler modele "Sakin A, Sakin B" diye anonim gider, yanıt gelince gerçek isimlere geri çevrilir. Model tarafsız bir özet ve uygulanabilir öneriler döndürür.
- **Sağlayıcılar:** `IAiClient` arayüzü, ortak kodu (zaman aşımı, geçici hatalarda 2 kez tekrar deneme, model bulunamazsa başka modele geçme, hata mesajları) içeren soyut `AiClientBase` sınıfı ve ondan türeyen `GeminiClient` ile `OpenAiClient`. `FakeAiClient` internete çıkmadan hazır yanıtlar döner (demo modu ve testler için).
- **Hata yönetimi:** Model geçerli JSON döndürmezse bir kez daha sorulur. Yine olmazsa ya da servise ulaşılamazsa `AiServiceException` fırlatılır ve kullanıcı elle girişe yönlendirilir. Uygulama yapay zeka olmadan da çalışır.

### API anahtarını ayarlamak

1. `src/CoHome.WinUI` klasöründeki `appsettings.example.json` dosyasını aynı klasörde `appsettings.Local.json` adıyla kopyalayın.
2. `ApiKey` alanına Gemini API anahtarınızı yazın. `Model` alanını boş bırakın: uygulama, anahtarınızın erişebildiği modelleri Google'dan sorup uygun bir "flash" modelini kendisi seçer. Google eski bir modeli kaldırırsa da otomatik olarak başka bir modele geçer. OpenAI kullanmak için `Provider` alanını `OpenAI` yapın.
3. Uygulamayı çalıştırıp **Ev ayarları > Hesabım** sekmesindeki **Yapay zeka bağlantısını test et** düğmesine basın.

`appsettings.Local.json` `.gitignore` içindedir, repoya eklenmez. Anahtar girilmezse uygulama demo modunda çalışır. Anahtar `COHOME_AI_KEY` ortam değişkeniyle de verilebilir.

## Arayüz (CoHome.WinUI)

Uygulama giriş ekranıyla açılır. Kayıt olurken yeni bir ev kurulabilir ya da ev yöneticisinden alınan davet koduyla var olan bir eve katılınabilir. Giriş yapınca solda menü, ortada seçili modül bulunan ana pencere açılır.

| Modül | Neler yapılır |
|---|---|
| Ana sayfa | Bakiyem, bu ayki harcama, uyum skorum, yaklaşan ve geciken görevlerim, benimle ilgili ödemeler, son gönderiler, azalan stok |
| Giderler | Aylık gider listesi, yeni gider (eşit / yüzdelik / kalem bazlı), fişten gider (yapay zeka), ayrıntı ve silme |
| Bakiyeler | Net bakiyeler, borç sadeleştirme önerisi, ödeme kaydı, alıcının onayı |
| Görevler | Haftalık çizelge, tamamlama, müsaitlik (sınav haftası, seyahat), yönetici için görev atama, taşıma ve akıllı dağıtım sihirbazı |
| Stok ve alışveriş | Stok miktarları, azalan ürünler, alışveriş listesi, "aldım" |
| Duyurular | Duyuru, arıza ve şikayetler; şikayet için yapay zeka arabulucu ve önerisini tek tıkla uygulama |
| Rapor ve skor | Aylık rapor önizlemesi, PDF olarak kaydetme, uyum skorları ve geçmişi |
| Ev ayarları | Ev bilgileri, davet kodu, sakinler, odalar, gider kategorileri, görev tanımları, şifre değiştirme, yapay zeka testi |

**Modüler yapı.** Her modül `ModuleBase` sınıfından türeyen bağımsız bir `UserControl`'dür. Ana pencere modülleri yalnızca `ModuleCatalog` listesinden tanır; yeni bir modül eklemek için sınıfı yazıp listeye bir satır eklemek yeterlidir. Ekleme/düzenleme pencereleri `DialogBase` sınıfından türer. Hataların gösterimi (`ErrorHandler`), renkler (`Theme`) ve tablo ayarları (`Ui`) tek yerde toplandığı için DevExpress'e geçişte değişiklikler büyük ölçüde bu yardımcı sınıflarda kalır.

## Kurulum ve çalıştırma

### Gereksinimler

- Visual Studio 2026, şu iş yükleriyle:
  - **.NET masaüstü geliştirme** (.NET desktop development)
  - **Veri depolama ve işleme** (Data storage and processing). SQL Server LocalDB bununla gelir.

### Adımlar

1. Repoyu klonlayın:
   ```
   git clone https://github.com/incilayyyyy/CoHome.git
   ```
2. `CoHome.slnx` dosyasını Visual Studio ile açın. Visual Studio'dan klonladıysanız proje klasör görünümünde açılabilir; o zaman Solution Explorer'da `CoHome.slnx` dosyasına çift tıklayın.
3. Solution Explorer'da `CoHome.WinUI` projesine sağ tıklayıp **Set as Startup Project** deyin.
4. **F5** ile çalıştırın.

Uygulama ilk açılışta `CoHomeDb` veritabanını LocalDB üzerinde kendisi oluşturur, tüm migration'ları uygular ve örnek evi ekler. Elle bir şey çalıştırmanız gerekmez.

### Örnek veri

Örnek ev: **Moda Öğrenci Evi** (davet kodu `MODA26`)

| Ad | E-posta | Rol |
|---|---|---|
| Ayşe Yılmaz | ayse@cohome.demo | Ev yöneticisi |
| Burak Demir | burak@cohome.demo | Sakin |
| Can Kaya | can@cohome.demo | Sakin |
| Deniz Arslan | deniz@cohome.demo | Sakin |

Tüm demo hesaplarının şifresi: `Demo123!`

### Yeni migration eklemek

Visual Studio'da **Tools > NuGet Package Manager > Package Manager Console** açılır, **Default project** olarak `CoHome.DataAccess` seçilir:

```
Add-Migration MigrationAdi
Update-Database
```

## Gizli bilgiler

API anahtarları ve kişisel ayarlar repoya **eklenmez**. Bunlar `CoHome.WinUI` klasöründeki `appsettings.Local.json` dosyasında tutulur (bkz. API anahtarını ayarlamak). Bu dosya `.gitignore` içindedir. Fiş görselleri de repo dışında, `%LocalAppData%\CoHome\receipts` klasörüne kaydedilir.

## Testler

Algoritmalar (bölüştürme, borç sadeleştirme, uyum skoru, görev dağıtımı), yapay zeka istemcileri ve tüm servisler xUnit ile test edilir. Yapay zeka testleri gerçek API'ye bağlanmaz; sahte HTTP yanıtları ve demo modu kullanılır. Servis testleri her test için bellekte çalışan ayrı bir SQLite veritabanı kurar ve demo evin verisiyle çalışır. Bu yüzden LocalDB gerekmez.

Visual Studio'da **Test > Test Explorer** üzerinden ya da komut satırından:

```
dotnet test
```
