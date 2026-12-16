# Bilgi İşlem Envanter Takip Sistemi

Hastane bilgi işlem birimleri için geliştirilmiş, cihaz envanterini ve cihazlara yapılan arıza, bakım ve yazılım işlemlerini takip eden bir ASP.NET Core MVC web uygulaması. Her cihaza sistem tarafından benzersiz bir envanter kodu verir, kasa ile RAM/disk gibi parçalar arasındaki ilişkiyi tutar ve personelin yetkisi dışındaki işlemleri admin onayına bağlar.

## Ekran Görüntüleri

| Cihaz envanteri | Cihaz detayı |
|---|---|
| ![Cihaz envanteri](docs/screenshots/cihaz-listesi.png) | ![Cihaz detayı](docs/screenshots/cihaz-detay.png) |

<p align="center"><img src="docs/screenshots/mobil-cihaz-detay.png" alt="Mobil cihaz detayı" width="280"></p>

Ekran görüntülerindeki cihazlar örnek veridir.

## Özellikler

- **Cihaz envanteri:** Cihaz ekleme, listeleme, detay ve genel bilgi düzenleme. Liste ekranında toplam, aktif, arızalı ve depodaki cihaz sayılarını gösteren özet kartlar; cihaz kodu, ad, seri no, kategori ve durum filtresi.
- **Otomatik cihaz kodu:** Kod kullanıcıdan alınmaz; seçilen kategorinin ön ekine göre sistem üretir (`KSA-000001`, `YZC-000001`). Veritabanında benzersizdir.
- **Ana cihaz / alt parça ilişkisi:** Hangi kategorinin ana cihaz olabileceği (Kasa, Sunucu) ve hangisinin bir ana cihaza bağlanabileceği (RAM, Disk, Ekran Kartı) kategori kaydında tutulur. Ana cihaz seçimi, sunucu tarafında arama yapan bir alanla yapılır.
- **Kategoriye göre teknik özellikler:** Her kategori için ayrı teknik alanlar tanımlanır. Alanlar metin, sayı (birimli: GB, MHz, DPI…), seçim listesi veya evet/hayır tipindedir.
- **İşlem geçmişi:** Arıza Kaydı, Periyodik Bakım, Parça Değişimi / Yükseltme, Format / Yazılım Kurulumu ve Hurdaya Ayırma işlemleri ayrı kayıt olarak tutulur. Arıza kaydı cihazı otomatik olarak *Arızalı*, hurdaya ayırma *Hurda* durumuna geçirir. Durum değişimi serbest metin yerine önceki ve sonraki durum alanlarıyla saklanır. Cihaz durumu genel bilgi düzenleme ekranından değiştirilemez; her değişiklik bir işlem kaydı üzerinden yapıldığı için durum geçmişi eksiksiz kalır.
- **Rol ve yetki kontrolü:** Admin ve Personel rolleri. Personel yalnızca kendi eklediği cihazları düzenleyebilir ve bu cihazlara işlem kaydı açabilir.
- **Admin onaylı işlem talebi:** Personel, başkasının eklediği bir cihaz için işlem talebi oluşturur. Admin talebi onaylarsa işlem kaydı ve gerekiyorsa durum değişikliği otomatik oluşur; reddederken karar notu yazmak zorunludur.
- **Admin paneli:** Kullanıcı yönetimi (ekleme, düzenleme, pasifleştirme), kategori yönetimi ve kategori bazlı teknik özellik tanımları.

## Kullanılan Teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 8), C# |
| Veri erişimi | Entity Framework Core 8 (Code First, Migrations) |
| Veritabanı | Microsoft SQL Server (Express) |
| Kimlik doğrulama | Cookie tabanlı authentication, rol bazlı yetkilendirme, `PasswordHasher` ile şifre hashleme |
| Arayüz | Razor Views, Bootstrap 5, jQuery Validation, vanilla JavaScript |

## Proje Yapısı

```
├── Controllers/          İstekleri karşılayan MVC controller'ları
│   ├── CihazController.cs              Cihaz listeleme, ekleme, detay, düzenleme, üst cihaz arama
│   ├── IslemKaydiController.cs         Arıza/bakım işlem kayıtları
│   ├── IslemTalebiController.cs        İşlem talebi, admin onay/red
│   ├── AdminController.cs              Kullanıcı ve kategori yönetimi
│   ├── AdminTeknikOzellikController.cs Kategori bazlı teknik özellik tanımları
│   └── AccountController.cs            Giriş / çıkış
├── Models/               Entity sınıfları, enum'lar ve ViewModel'ler
├── Data/
│   ├── AppDbContext.cs    EF Core DbContext, indeks ve ilişki kuralları
│   └── DbInitializer.cs   Migration'ları uygular, varsayılan admin, kategori ve teknik alanları ekler
├── Services/             Controller dışında tutulan iş kuralları
│   ├── CihazKodService.cs         Kategori ön ekine göre cihaz kodu üretimi
│   └── TeknikOzellikService.cs    Teknik özellik değerlerinin hazırlanması ve doğrulanması
├── Helpers/              Enum etiketleri ve oturum yardımcıları
├── Migrations/           EF Core migration dosyaları
├── Views/                Razor arayüzleri
├── wwwroot/              CSS, JavaScript ve istemci kütüphaneleri
├── tests/
│   └── BilgiIslemEnvanterV2.Tests/  xUnit testleri (EF Core InMemory)
└── docs/screenshots/     README ekran görüntüleri
```

## Teknik Detaylar

- **ViewModel ile kontrollü veri akışı:** Formlar entity sınıflarını doğrudan almaz. Cihaz kodu, kategori ve ekleyen kullanıcı gibi sistem alanları formdan okunmaz; kayıt sırasında sunucu tarafında belirlenir. Ekleyen kullanıcı oturumdan alınır.
- **Sunucu tarafı doğrulama:** Arayüzde devre dışı bırakılan alanlar (ör. alt parça olmayan bir kategoride üst cihaz) Controller'da `ModelState` ile tekrar kontrol edilir. Teknik özelliklerde sayı ve seçim değerleri de sunucuda doğrulanır.
- **Veritabanı kuralları:** Cihaz kodu, kategori adı, kategori ön eki ve kullanıcı adı için benzersiz indeksler; garanti bilgisi için check constraint (garanti yoksa bitiş tarihi tutulmaz); ilişkilerde `Restrict` silme davranışı. Enum'lar okunabilir olması için veritabanında metin olarak saklanır.
- **Veri bütünlüğü korumaları:** Cihaz kaydı olan kategorinin kod ön eki değiştirilemez. Kullanımda olan ana cihaz / alt parça ayarı kapatılamaz. Sistemde her zaman en az bir aktif admin kalır.
- **Servis katmanı ve dependency injection:** Kod üretimi ve teknik özellik işlemleri `ICihazKodService` ve `ITeknikOzellikService` arayüzleriyle Controller'lara enjekte edilir.
- **Otomatik kurulum:** Uygulama açılırken bekleyen migration'lar uygulanır; boş veritabanında varsayılan admin, 11 cihaz kategorisi ve bu kategorilerin teknik alanları oluşturulur.

## Kurulum ve Çalıştırma

### Gereksinimler

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- SQL Server Express (veya LocalDB / başka bir SQL Server örneği)

### Adımlar

```bash
git clone https://github.com/BeratDinler/bilgi-islem-envanter-takip-sistemi.git
cd bilgi-islem-envanter-takip-sistemi
dotnet restore
dotnet run --launch-profile http
```

Uygulama `http://localhost:5019` adresinde açılır (`https` profiliyle `https://localhost:7078`). Veritabanı ilk çalıştırmada otomatik oluşturulur; ayrıca `dotnet ef database update` çalıştırmaya gerek yoktur.

### Veritabanı bağlantısı

Varsayılan bağlantı `appsettings.json` içinde yerel SQL Server Express örneğini kullanır:

```
Server=.\SQLEXPRESS;Database=BilgiIslemEnvanterV2Db;Trusted_Connection=True;...
```

Farklı bir sunucu kullanmak için dosyayı değiştirmek yerine ortam değişkeniyle geçersiz kılabilirsiniz. Örneğin LocalDB için (PowerShell):

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=BilgiIslemEnvanterV2Db;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet run --launch-profile http
```

### Migration araçları (isteğe bağlı)

Model değişikliği yapıp yeni migration oluşturmak için projede yerel `dotnet-ef` aracı tanımlıdır:

```bash
dotnet tool restore
dotnet ef migrations add <MigrationAdi>
```

## Demo Hesap

Boş bir veritabanıyla ilk çalıştırmada aşağıdaki admin hesabı oluşturulur:

| Kullanıcı adı | Şifre | Rol |
|---|---|---|
| `admin` | `Admin123!` | Admin |

Personel hesapları Admin Paneli → Kullanıcı Yönetimi ekranından eklenir. Uygulamayı gerçek ortamda kullanmadan önce admin şifresini değiştirin.

### Örnek kullanım akışı

1. `admin` ile giriş yapın ve **Yeni Cihaz Ekle** ile Kasa kategorisinde bir cihaz ekleyin; sistem `KSA-000001` kodunu üretir.
2. RAM kategorisinde bir cihaz ekleyip ana cihaz alanında az önce eklenen kasayı arayarak seçin.
3. Kasanın detay sayfasında teknik özellikleri doldurun ve **İşlem Kaydı Ekle** ile bir arıza kaydı açın; cihaz durumu *Arızalı* olur.
4. Admin Panelinden bir personel ekleyip o hesapla giriş yapın; admin'in eklediği cihaz için doğrudan işlem kaydı yerine işlem talebi oluşturulabildiğini görün.

## Testler

`tests/BilgiIslemEnvanterV2.Tests` projesi xUnit ve EF Core InMemory sağlayıcısıyla çalışır; SQL Server gerektirmez. 14 test şunları kontrol eder:

- **Cihaz kodu üretimi:** ilk kod, sıra numarasının artması, kategoriler arası bağımsızlık, pasif kategori
- **Yetki kuralları:** admin, cihazı ekleyen personel ve başka personel için işlem kaydı ve düzenleme izinleri
- **Durum geçişleri:** arıza ve hurdaya ayırma kayıtlarının cihaz durumunu otomatik güncellemesi, düzenleme ekranının durumu değiştirmemesi
- **İşlem talebi akışı:** onaylanan talebin işlem kaydına dönüşmesi, karar notu olmadan reddedilememesi, aynı talebin iki kez onaylanamaması

```bash
dotnet test BilgiIslemEnvanterV2.sln
```

## Yol Haritası

- Hurda durumundaki cihazların yeni işlem ve ana cihaz seçiminden hariç tutulması
- Pasifleştirilen veya rolü değiştirilen kullanıcıların oturumlarının anında sonlandırılması
- Parça değişimi için eski ve yeni parçayı tek akışta yöneten bir sihirbaz
- Personelin listede olmayan kategoriler için kategori talebi oluşturabilmesi
- Gerçek SQL Server üzerinde çalışan entegrasyon testleri ve GitHub Actions ile otomatik test
- Envanter listesinin Excel/PDF olarak dışa aktarılması
