# VetClinicSystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası:** `B241210043`
- **Adı Soyadı:** `ÖMER FARUK ALADAĞ`
- **Ders Grubu:** `1-B`
- **GitHub Bağlantısı:** https://github.com/omrraldg/VetClinicSystem

---

## 1. Proje Tanıtımı

**VetClinicSystem**, ASP.NET Core MVC (.NET 10 LTS) ve PostgreSQL kullanılarak geliştirilen çoklu klinik destekli bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

### Temel Özellikler
- **Çoklu Klinik ve Hizmet Yönetimi:** Birden fazla veteriner kliniğinin adres, telefon, çalışma saatleri ile sundukları hizmetlerin (süre ve ücret bilgileriyle) tam CRUD yönetimi.
- **Veteriner Hekim ve Müsaitlik Yönetimi:** Hekimlerin uzmanlık alanları, verebildikleri hizmetler (çoka-çok ilişki) ve haftalık müsaitlik dilimlerinin tanımlanması. Admin yeni hekim eklediğinde otomatik olarak `Veteriner` rolünde kullanıcı hesabı da oluşturulur.
- **Evcil Hayvan ve Aşı Takibi:** Hayvan sahipleri birden fazla evcil hayvan (isteğe bağlı fotoğraf yükleme ile) ve aşı kayıtları (yapıldığı tarih, bir sonraki doz tarihi, yaklaşan/gecikmiş aşı rozetleri) yönetebilir.
- **Randevu Sistemi ve Çakışma Kontrolü:** Hizmet süresi dahil edilerek hekimin müsaitlik aralığı ve mevcut randevularıyla çakışma kontrolü yapılır. Randevular `Bekliyor` durumunda oluşur; Admin veya ilgili Veteriner onaylar/reddeder ve tamamlanan randevulara muayene notu girer.
- **Rol Bazlı Yetkilendirme ve IDOR Koruması:** `Admin`, `Veteriner` ve `Uye` olmak üzere 3 rol bulunur. Bir üye adres çubuğunda `id` değiştirerek başka bir üyenin hayvanına, aşısına veya randevusuna erişemez (`403 Forbidden`).
- **Ortak Servis Katmanı:** MVC sayfaları, REST API uçları ve MCP araçlarının tamamı aynı `Services/` katmanını (`IClinicService`, `IServiceCatalogService`, `IVeterinarianService`, `IPetService`, `IVaccinationService`, `IAppointmentService`, `IReportService`) kullanır; iş kuralları tek yerde yazılmıştır.
- **REST API ve LINQ Raporlama:** DTO tabanlı, doğru HTTP durum kodları (`200`, `201`, `400`, `401`, `403`, `404`) döndüren API uçları ve Admin Raporlama ekranı.
- **Yapay Zekâ Entegrasyonu (MCP Sunucusu):** `ModelContextProtocol.AspNetCore` kullanılarak geliştirilen, kullanıcı bazlı Bearer Token ile korunan 4 araçlı MCP sunucusu (`/mcp`).

### Kullanılan Teknolojiler
- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı & ORM:** PostgreSQL, Entity Framework Core 10 (Code First, Migration), LINQ
- **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (`Admin`, `Veteriner`, `Uye`) + ASP.NET Core DataProtection Bearer Token (MCP için)
- **Yapay Zekâ Entegrasyonu:** `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery Validation (istemci + sunucu doğrulaması)

---

## 2. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur (OwnerId)"
    ApplicationUser ||--o| Veterinarian : "hekim profili (1-1)"
    Clinic ||--o{ Service : "sunar"
    Clinic ||--o{ Veterinarian : "calistirir"
    Veterinarian ||--o{ VeterinarianService : "verebilir"
    Service ||--o{ VeterinarianService : "atanir"
    Veterinarian ||--o{ VeterinarianAvailability : "musaitlik"
    Pet ||--o{ Vaccination : "asi kaydi"
    Pet ||--o{ Appointment : "randevu alir"
    Veterinarian ||--o{ Appointment : "muayene eder"
    Service ||--o{ Appointment : "hizmeti icerir"

    ApplicationUser {
        string Id PK
        string FullName
        string Email
        string PasswordHash
        datetime CreatedAt
    }

    Clinic {
        int Id PK
        string Name
        string Address
        string PhoneNumber
        time OpeningTime
        time ClosingTime
    }

    Service {
        int Id PK
        string Name
        string Description
        int DurationMinutes
        decimal Price
        int ClinicId FK
    }

    Veterinarian {
        int Id PK
        string FullName
        string Specialization
        string Bio
        int ClinicId FK
        string UserId FK
    }

    VeterinarianService {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }

    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }

    Pet {
        int Id PK
        string Name
        string Species
        string Breed
        date DateOfBirth
        decimal WeightKg
        string PhotoUrl
        string OwnerId FK
    }

    Vaccination {
        int Id PK
        string VaccineName
        date DateAdministered
        date NextDueDate
        string Notes
        int PetId FK
    }

    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        date AppointmentDate
        time StartTime
        time EndTime
        int DurationMinutes
        decimal Price
        int Status
        string ExaminationNotes
        datetime CreatedAt
    }
```

### Tasarım Notları
- `VeterinarianService` tablosunda `(VeterinarianId, ServiceId)` **bileşik birincil anahtar (Composite PK)** kullanılarak aynı hizmetin aynı hekime birden fazla kez atanması engellenmiştir.
- `Appointment` tablosunda randevu anındaki `DurationMinutes` ve `Price` değerleri **anlık kopya (snapshot)** olarak saklanır; böylece hizmet fiyatı sonradan güncellense bile geçmiş randevu ve ciro raporları etkilenmez.
- Geçmiş randevuların kazara silinmemesi için `Appointment` ilişkilerinde `DeleteBehavior.Restrict`, evcil hayvan silindiğinde aşılarının temizlenmesi için `Vaccination` ilişkisinde `DeleteBehavior.Cascade` kullanılmıştır.

---

## 3. Kurulum ve Çalıştırma

1. Depoyu klonlayın:
   ```bash
   git clone https://github.com/omrraldg/VetClinicSystem.git
   cd VetClinicSystem/VetClinicSystem
   ```
2. PostgreSQL bağlantı dizesini **User Secrets** ile tanımlayın (parolalar kesinlikle `appsettings.json` dosyasına veya GitHub deposuna konmaz):
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VetClinicDb;Username=postgres;Password=PAROLANIZ"
   ```
3. Veritabanı tablolarını oluşturun ve uygulamayı başlatın:
   ```bash
   dotnet ef database update
   dotnet run
   ```
4. Varsayılan Admin hesabı uygulama başlangıcında (`DbInitializer`) otomatik olarak oluşturulur:
   - **E-posta:** `b241210043@sakarya.edu.tr`
   - **Şifre:** `sau`

---

## 4. REST API Uçları ve Örnek İstek/Cevaplar

Tüm API uçları Entity yerine **DTO** döndürür ve uygun HTTP durum kodlarını (`200`, `201`, `400`, `401`, `403`, `404`) kullanır.

| Metot | Uç Nokta | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinarians?clinicId=&specialization=` | Herkese açık | Tüm veterinerleri LINQ ile klinik/uzmanlığa göre filtreler (`200`) |
| `GET` | `/api/veterinarians/{id}` | Herkese açık | Tekil veteriner bilgisini döner (`200` / `404`) |
| `GET` | `/api/veterinarians/available?serviceId=1&date=2026-12-20` | Herkese açık | Belirli tarih ve hizmet için uygun hekim ve boş saatleri döner (`200` / `400` / `404`) |
| `GET` | `/api/pets/{petId}/vaccinations` | Giriş zorunlu (IDOR korumalı) | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (`200` / `401` / `403` / `404`) |
| `GET` | `/api/reports/revenue?clinicId=&fromDate=&toDate=` | `Admin` | Hizmet türüne göre randevu sayısı ve ciro raporu (`LINQ GroupBy`) (`200` / `400` / `401` / `403`) |
| `POST` | `/api/appointments` | Giriş zorunlu | Çakışma kontrollü yeni randevu oluşturur (`201 Created` / `400 Bad Request`) |
| `GET` | `/api/appointments/{id}` | Giriş zorunlu (IDOR korumalı) | Tekil randevu özetini döner (`200` / `403` / `404`) |

### Örnek İstek ve Cevap (`GET /api/veterinarians/available`)

**İstek:**
```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21 HTTP/1.1
Host: localhost:5296
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Ayşe Yılmaz",
    "specialization": "Küçük Hayvan, Cerrahi",
    "clinicName": "Serdivan Pati Veteriner Kliniği",
    "availableTimes": ["09:00", "09:30", "10:30", "11:00", "14:00"]
  }
]
```

### Örnek Hata Cevabı (`404 Not Found`)

**İstek:** `GET /api/veterinarians/999`
```json
{
  "error": "ID=999 olan veteriner hekim bulunamadı."
}
```

---

## 5. Yapay Zekâ Entegrasyonu — MCP (Model Context Protocol)

Uygulama, `ModelContextProtocol.AspNetCore` paketi ile **`/mcp`** adresinde Streamable HTTP tabanlı bir MCP sunucusu barındırır.

### Güvenlik ve Kullanıcı İzolasyonu
- `/mcp` ucu `McpPolicy` yetkilendirme politikası ile korunur; kimlik doğrulaması olmayan istekler **`401 Unauthorized`** alır.
- Giriş yapmış kullanıcılar üst menüdeki **MCP Token** (`/Account/McpToken`) sayfasından kendi hesaplarına özel, ASP.NET Core DataProtection ile imzalanmış Bearer Token alabilirler.
- Tüm MCP araçları oturum açmış kullanıcının `ClaimTypes.NameIdentifier` kimliğini okuyarak yalnızca **ilgili kullanıcının kendi verilerini** döndürür veya kendi hayvanı için işlem yapar.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `hayvanlarim` | Okuma | *(yok)* | Kullanıcının hesabına kayıtlı evcil hayvanları listeler |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-MM-DD`) | Seçilen hizmet ve tarih için uygun hekimleri ve boş saatleri döner |
| `asi_takvimi` | Okuma | `hayvanAdi` | Kullanıcının belirttiği evcil hayvanının geçmiş ve yaklaşan aşılarını döner |
| `randevu_olustur` | **Veri Yazma** | `petId`, `veterinerId`, `hizmetId`, `tarih`, `baslangicSaati` | `Bekliyor` durumunda randevu oluşturur; çakışma/uygunsuzluk varsa nedenini açıklar |

### MCP Inspector ile Test Adımları
1. Uygulamayı başlatın (`dotnet run --project VetClinicSystem`).
2. Tarayıcıdan giriş yapıp `/Account/McpToken` sayfasından `Bearer ...` token değerini kopyalayın.
3. İkinci terminalde `npx @modelcontextprotocol/inspector` komutunu çalıştırın.
4. **Transport Type:** `Streamable HTTP`, **URL:** `http://localhost:5296/mcp`, **Header:** `Authorization: Bearer <token>` bilgilerini girip bağlanın.

---

## 6. Ekran Görüntüleri

> *(Ekran görüntüleri `docs/screenshots/` klasöründe saklanmaktadır.)*

- **Ana Sayfa ve Admin Paneli:**
  ![Admin Paneli](docs/screenshots/admin-panel.png)
- **Evcil Hayvan ve Aşı Takibi:**
  ![Evcil Hayvan Detay](docs/screenshots/pet-details.png)
- **Randevu Alma ve Çakışma Kontrolü:**
  ![Randevu Sistemi](docs/screenshots/appointments.png)
- **REST API Raporlama Ekranı:**
  ![REST API Raporlar](docs/screenshots/reports-api.png)
- **MCP Inspector Araç Çağrıları (`asi_takvimi`, `uygun_saatler`, `randevu_olustur`):**
  ![MCP Inspector](docs/screenshots/mcp-inspector.png)
