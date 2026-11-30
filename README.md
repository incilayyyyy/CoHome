# CoHome

**CoHome**, öğrenci evlerinde birlikte yaşayan arkadaşların giderlerini, ev işlerini, stoklarını ve iletişimini tek yerde yönetmesini sağlayan bir **Windows Forms masaüstü uygulamasıdır**. Nesne Yönelimli Programlama dersi dönem projesi olarak geliştirilmektedir.

Evdeki herkes kendi hesabıyla giriş yapar. İki rol vardır: **ev yöneticisi** ve **sakin**.

## Özellikler

| Özellik | Durum |
|---|---|
| Ev, oda ve sakin yönetimi | Veritabanı hazır |
| Ortak giderler ve bölüştürme (eşit, yüzdelik, kalem bazlı) | Veritabanı hazır |
| Görev çizelgesi, alışveriş listesi ve stok | Veritabanı hazır |
| Duyuru, arıza ve şikayet | Veritabanı hazır |
| Ev Uyum Skoru | Planlandı |
| Borç sadeleştirme algoritması | Planlandı |
| Fiş fotoğrafından gider oluşturma (yapay zeka) | Planlandı |
| Yapay zeka arabulucu | Planlandı |
| Akıllı görev dağıtımı (müsaitliğe göre) | Planlandı |
| Aylık PDF ev raporu | Planlandı |

## Kullanılan teknolojiler

- Visual Studio 2026, C#, .NET 10, Windows Forms
- DevExpress WinForms (arayüz, sonraki aşamada eklenecek)
- SQL Server LocalDB + Entity Framework Core 10 (Code First, migration)
- Google Gemini / OpenAI API (HttpClient ile)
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
2. `CoHome.slnx` dosyasını Visual Studio ile açın.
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

API anahtarları ve kişisel ayarlar repoya **eklenmez**. `CoHome.WinUI` klasöründe `appsettings.Local.json` adında bir dosya oluşturup `appsettings.json` içindeki değerleri orada ezebilirsiniz. Bu dosya `.gitignore` içindedir.

## Testler

Visual Studio'da **Test > Test Explorer** üzerinden ya da komut satırından:

```
dotnet test
```
