# Grand Horizon Otel Yönetim Otomasyonu

C#, **.NET 8**, **DevExpress WinForms (26.1.7)**, **Entity Framework Core (Code First)** ve **SQLite** ile geliştirilmiş profesyonel, katmanlı mimarili masaüstü otel yönetim uygulamasıdır.

> **Not (DevExpress Sürümü Hakkında):** Bilgisayardaki yerel `DevExpress 26.2.3` NuGet paketi yalnızca `net10.0-windows` ve `net11.0-windows` hedef çerçevelerini desteklemektedir. Bu ortamda `.NET 9.0.305 SDK` kurulu olduğundan (ve `net8.0-windows` / Visual Studio 2022 uyumluluğu için) NuGet.org üzerinden **`DevExpress.Win.Design 26.1.7`** sürümü kullanılmıştır. Lisans dosyası `%AppData%\DevExpress\DevExpress_License.txt` konumundan otomatik tanınmaktadır.

---

## Teknik Yığın

- **Platform:** .NET 8 (`net8.0-windows`) — Visual Studio 2022 ile tam uyumlu
- **Arayüz:** DevExpress WinForms 26.1.7 (`FluentDesignForm`, `AccordionControl`, `WXI` modern tema, açık/koyu palet seçici, `GridControl`, `TileControl`, `SchedulerControl`, `ChartControl`, `PivotGridControl`, `XtraReport`, `SplashScreen`, `WaitForm`, SVG ikonlar)
- **Veritabanı:** SQLite + Entity Framework Core 8.0.14 (Code First, otomatik migration ve seed data)
- **Güvenlik:** PBKDF2-SHA256 tuzlu (salted) şifre hashleme ve rol bazlı yetkilendirme
- **Yerelleştirme:** Türkçe (`tr-TR`), para birimi `₺`, tarih formatı `gg.AA.yyyy`

---

## Katmanlı Mimari

| Proje | Sorumluluk |
| :--- | :--- |
| **`OtelYonetim.Entities`** | Domain varlıkları (`Models`), `Enums` (Türkçe açıklamalarıyla), DTO'lar ve `ServiceResult` |
| **`OtelYonetim.Data`** | `OtelDbContext`, EF Core migration (`InitialCreate`), `DbSeeder` (örnek veriler), `PasswordHasher` |
| **`OtelYonetim.Services`** | İş kuralları servisleri (`Auth`, `Room`, `Guest`, `Reservation`, `FrontDesk`, `Folio`, `Payment`, `Housekeeping`, `Dashboard`, `Report`, `Settings`), doğrulama ve loglama |
| **`OtelYonetim.UI`** | DevExpress formları, modül UserControl ekranları, `XtraReport` rapor oluşturucuları ve tema/SVG yardımcıları |

---

## Kurulum ve Çalıştırma

### Visual Studio 2022 ile
1. `OtelYonetim.sln` dosyasını Visual Studio 2022 ile açın.
2. Başlangıç projesi olarak **`OtelYonetim.UI`** seçili olduğundan emin olun.
3. **F5** tuşuna basarak derleyin ve çalıştırın.
4. İlk açılışta SQLite veritabanı (`bin\Debug\net8.0-windows\Data\OtelYonetim.db`) otomatik olarak oluşturulur, migration uygulanır ve örnek veriler yüklenir.

### Komut Satırı (.NET CLI) ile
```powershell
dotnet restore OtelYonetim.sln
dotnet build OtelYonetim.sln
dotnet run --project OtelYonetim.UI
```

---

## Varsayılan Giriş Bilgileri

İlk çalıştırmada aşağıdaki test hesapları otomatik oluşturulur (Giriş ekranında hızlı doldurma butonları da mevcuttur):

| Kullanıcı Adı | Şifre | Rol | Erişebildiği Modüller |
| :--- | :--- | :--- | :--- |
| **`admin`** | `admin123` | Yönetici | Tüm modüller (Ayarlar, Kullanıcılar ve Raporlar dahil) |
| **`resepsiyon`** | `res123` | Resepsiyon | Dashboard, Odalar, Müşteriler, Rezervasyonlar, Check-in/Out, Folio, Ödeme/Fatura, Housekeeping |
| **`housekeeping`** | `hk123` | Housekeeping | Dashboard, Odalar, Housekeeping |
| **`hk2`** | `hk123` | Housekeeping | Dashboard, Odalar, Housekeeping |

---

## Modüller ve Özellikler

1. **Giriş ve Yetki:** PBKDF2 hash'li kimlik doğrulama, rol bazlı `AccordionControl` menü filtreleme, oturum kapatma/kullanıcı değiştirme.
2. **Dashboard:** 6 canlı KPI kartı (doluluk %, bugünkü giriş/çıkış, oda durumu, aylık tahsilat, bekleyen bakiye), 3 `ChartControl` grafiği (14 günlük doluluk trendi, 6 aylık gelir, oda tipi dağılımı) ve bugünkü giriş/çıkış tabloları.
3. **Oda Yönetimi:** Oda tipleri (Tek, Çift, Suit, Aile), kat bazlı renkli **`TileControl`** görünümü (Boş: yeşil, Dolu: kırmızı, Kirli: turuncu, Bakımda: gri), sağ tık hızlı durum menüsü ve `GridControl` yönetimi.
4. **Müşteri Yönetimi:** T.C. kimlik/pasaport doğrulama, e-posta/telefon kontrolü, VIP işaretleme, anlık arama ve master-detail **geçmiş konaklamalar** görünümü.
5. **Rezervasyon:** **`SchedulerControl` (Timeline View)** üzerinde oda bazlı zaman çizelgesi, sürükle-bırak tarih/oda taşıma, tarih çakışma kontrolü, müsait oda sorgulama, pansiyon tipi (Oda-Kahvaltı, Yarım, Tam, Sadece Oda), ön ödeme, iptal ve no-show.
6. **Check-in / Check-out:** Rezervasyondan tek tıkla check-in, erken giriş/geç çıkış ücreti, oda değiştirme (eski odayı otomatik kirli yapıp housekeeping görevi açar), check-out'ta otomatik fatura kesme ve temizlik listesine aktarma.
7. **Folio ve Ekstra Hizmetler:** Odaya harcama ekleme (minibar, restoran, çamaşır, spa, oda servisi), KDV hesaplama, indirim, ayrı **Hizmet Tanımları** yönetim sekmesi.
8. **Ödeme ve Fatura:** Nakit / Kredi Kartı / Havale-EFT, kısmi/ara ödeme, **`XtraReport`** ile profesyonel yazdırılabilir fatura/folyo önizleme ve PDF dışa aktarma.
9. **Housekeeping:** Kirli oda görev listesi, personel atama, iş akışı butonları (`Kirli → Temizleniyor → Hazır`; Hazır yapıldığında oda durumu otomatik **Boş** olur).
10. **Raporlar:** **`PivotGridControl`** gelir analizi, günlük/aylık doluluk ve müşteri analiz raporları; **`XtraReport`**, PDF ve Excel (`.xlsx`) dışa aktarma.
11. **Ayarlar & Yönetim:** Otel bilgileri, KDV oranı, sezonluk fiyat çarpanı, giriş/çıkış saatleri, tek tıkla **veritabanı yedekleme**, kullanıcı yönetimi ve sistem işlem logları (Audit Log).

---

## İlk Çalıştırma Örnek Verileri (Seed Data)

- **4** Oda Tipi (`Tek`, `Çift`, `Suit`, `Aile`)
- **30** Oda (3 kat × 10 oda; aktif dolu, kirli ve bakımda örnekleriyle)
- **20** Müşteri (VIP ve yabancı misafir örnekleri dahil)
- **15** Rezervasyon (geçmiş, konaklayan, bugünkü giriş/çıkış, gelecek ve iptal kayıtlarıyla)
- **12** Ekstra Hizmet Tanımı (Minibar, Restoran, Spa, Çamaşırhane, Transfer vb.)
- **4** Kullanıcı (`admin`, `resepsiyon`, `housekeeping`, `hk2`)

---

## Veritabanı ER Diyagramı (Mermaid)

```mermaid
erDiagram
    User ||--o{ Reservation : "oluşturur"
    User ||--o{ FolioItem : "ekler"
    User ||--o{ Payment : "tahsil eder"
    User ||--o{ Invoice : "düzenler"
    User ||--o{ HousekeepingTask : "atanır"

    RoomType ||--o{ Room : "sınıflandırır"
    Room ||--o{ Reservation : "ayrılır"
    Room ||--o{ HousekeepingTask : "temizlik görevi"

    Guest ||--o{ Reservation : "yapar"
    Guest ||--o{ Invoice : "adına kesilir"

    Reservation ||--o{ FolioItem : "harcama kalemleri"
    Reservation ||--o{ Payment : "ödemeler"
    Reservation ||--o{ Invoice : "faturalar"

    ServiceDefinition ||--o{ FolioItem : "hizmet referansı"

    User {
        int Id PK
        string Username UK
        string PasswordHash
        string FullName
        enum Role
        string Email
        string Phone
        bool IsActive
        datetime CreatedAt
        datetime LastLoginAt
    }

    RoomType {
        int Id PK
        string Name
        string Code UK
        decimal BasePrice
        int DefaultCapacity
        string BedInfo
        int AreaSqm
        string Amenities
        string ColorHex
    }

    Room {
        int Id PK
        string RoomNumber UK
        int Floor
        int RoomTypeId FK
        int Capacity
        decimal NightlyPrice
        string Features
        enum Status
        bool IsActive
        string Notes
    }

    Guest {
        int Id PK
        string FirstName
        string LastName
        string IdentityNumber
        string Phone
        string Email
        string Address
        string City
        string Nationality
        datetime BirthDate
        bool IsVip
        string Notes
    }

    Reservation {
        int Id PK
        string ReservationCode UK
        int GuestId FK
        int RoomId FK
        datetime CheckInDate
        datetime CheckOutDate
        datetime ActualCheckInDate
        datetime ActualCheckOutDate
        int Adults
        int Children
        enum BoardType
        decimal RoomPricePerNight
        decimal BoardPricePerNight
        decimal SeasonalMultiplier
        decimal PrePayment
        decimal TotalAmount
        enum Status
    }

    ServiceDefinition {
        int Id PK
        string Name
        enum Category
        decimal UnitPrice
        decimal VatRate
        string Unit
        bool IsActive
    }

    FolioItem {
        int Id PK
        int ReservationId FK
        int ServiceDefinitionId FK
        enum ItemType
        string Description
        decimal Quantity
        decimal UnitPrice
        decimal VatRate
        decimal SubTotal
        decimal VatAmount
        decimal TotalAmount
        datetime TransactionDate
    }

    Payment {
        int Id PK
        int ReservationId FK
        decimal Amount
        enum Method
        enum PaymentType
        datetime PaymentDate
        string ReferenceNo
        string Description
    }

    Invoice {
        int Id PK
        string InvoiceNumber UK
        int ReservationId FK
        int GuestId FK
        datetime IssueDate
        decimal SubTotal
        decimal VatRate
        decimal VatAmount
        decimal DiscountAmount
        decimal TotalAmount
        decimal PaidAmount
        decimal Balance
    }

    HousekeepingTask {
        int Id PK
        int RoomId FK
        int AssignedToUserId FK
        enum Status
        enum Priority
        string Notes
        datetime CreatedAt
        datetime StartedAt
        datetime CompletedAt
    }

    HotelSetting {
        int Id PK
        string HotelName
        string Address
        string Phone
        string Email
        string TaxOffice
        string TaxNumber
        decimal DefaultVatRate
        decimal SeasonalMultiplier
        string ThemeName
        string PaletteName
        datetime LastBackupAt
    }

    ActivityLog {
        int Id PK
        int UserId
        string Username
        string Module
        string Action
        string Details
        datetime CreatedAt
    }
```

---

## Proje Raporu ve Örnek Çıktılar

- **Final Proje Raporu (PDF):** [`YMH219_Proje_Raporu_230541125_Zaim_Can_VAYIC.pdf`](YMH219_Proje_Raporu_230541125_Zaim_Can_VAYIC.pdf)
- **Final Proje Raporu (Word):** [`YMH219_Proje_Raporu_230541125_Zaim_Can_VAYIC.docx`](YMH219_Proje_Raporu_230541125_Zaim_Can_VAYIC.docx)
- **Örnek PDF Fatura Çıktısı:** [`Ornek_Fatura_Ciktisi.pdf`](Ornek_Fatura_Ciktisi.pdf)

> **Geliştiren:** 230541125 Zaim Can VAYİÇ — Fırat Üniversitesi, Teknoloji Fakültesi, Yazılım Mühendisliği Bölümü (`YMH219 – Nesne Tabanlı Programlama`)

---

## Proje İçi Güvenlik ve Loglama

- Uygulama çalışma anı hataları ve kritik işlemler `Logs\otel_YYYYMMDD.log` dosyasına ve `ActivityLogs` tablosuna kaydedilir.
- İlişkili kaydı olan oda tipleri, odalar, müşteriler, hizmet tanımları ve ödemeli rezervasyonların silinmesi iş kuralları seviyesinde engellenir.
