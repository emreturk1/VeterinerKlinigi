# VetCare - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

## Öğrenci Bilgileri

- **Üniversite:** Sakarya Üniversitesi
- **Fakülte:** Bilgisayar ve Bilişim Bilimleri Fakültesi
- **Bölüm:** Bilgisayar Mühendisliği
- **Ad Soyad:** Emre Türk
- **Öğrenci Numarası:** B231210028
- **Ders:** Web Programlama
- **Ders Grubu:** 2. öğretim A grubu
- **Dönem:** 2026-2027 Güz Dönemi
- **GitHub:** https://github.com/emreturk1/VeterinerKlinigi

## Projenin amacı

VetCare, hayvan sahiplerinin randevu almasını ve klinik ekibinin aynı kayıt üzerinden muayene sürecini takip etmesini sağlar. Üye, evcil hayvanını ve hizmeti seçtiğinde sistem klinik çalışma saatlerini, hekimin müsaitliğini ve hizmet süresini birlikte değerlendirir. Örneğin 10.00–10.30 arasındaki bir randevu, aynı hekim için 10.15 seçeneğini de kapatır.

| Rol | İşlemler |
|---|---|
| Üye | Evcil hayvanlarını kaydeder, randevu alır, aşı takvimini ve muayene geçmişini görüntüler. |
| Veteriner | Kendi randevularını onaylar veya reddeder, hastalarının aşılarını ve muayene notlarını kaydeder. |
| Admin | Kliniği, çalışma saatlerini, hizmetleri, uzmanlıkları ve hekimleri yönetir. Randevuları ve gelir raporlarını inceler. |

Yeni randevu **Bekliyor** durumunda açılır. Yönetici veya ilgili hekim talebi değerlendirir. Hekim, muayene tamamlandığında notunu kaydeder. Klinik gelir raporuna yalnızca tamamlanan randevular girer.

[Kurulum](#kurulum) · [Veritabanı](#veritabanı-modeli) · [REST API](#rest-api-uçları) · [Ekran görüntüleri](#ekran-görüntüleri)

## Kurulum

Uygulama C# ve ASP.NET Core MVC (.NET 10) ile geliştirildi. EF Core ve LINQ, SQLite veritabanına erişir. ASP.NET Core Identity kullanıcı ve rol yönetimini sağlar. Arayüzde Bootstrap 5, HTML, CSS, JavaScript ve jQuery kullanılır. MCP sunucusu ModelContextProtocol.AspNetCore paketini kullanır.

.NET 10 SDK ve Git kurulu bir bilgisayarda aşağıdaki komutları çalıştırın.

```powershell
git clone https://github.com/emreturk1/VeterinerKlinigi.git
Set-Location VeterinerKlinigi
dotnet restore
dotnet tool restore
dotnet build
```

Geliştirme ortamında başlangıç yöneticisi için `SeedAdmin:Email` ve `SeedAdmin:Password` değerlerini User Secrets ile yapılandırın. Aşağıdaki yer tutucuları yerel test bilgileriyle değiştirin. Parolaları ve erişim anahtarlarını depoya eklemeyin.

```powershell
dotnet user-secrets set "SeedAdmin:Email" "<yönetici e-postası>"
dotnet user-secrets set "SeedAdmin:Password" "<yerel test parolası>"
dotnet ef database update
dotnet run --launch-profile https
```

Terminaldeki HTTPS adresini açın. Boş veritabanında önce yönetici panelinden klinik, çalışma saatleri, hizmet ve hekim tanımlayın. Hekime hizmet ve müsaitlik atayın. Ardından üye olarak kaydolun ve bir evcil hayvan ekleyin. Randevu formunda hekimin çalıştığı bir gün seçin.

## Veritabanı Modeli

Aşağıdaki ER diyagramı uygulamanın temel ilişkilerini gösterir. Identity altyapısından yalnızca kullanıcı tablosu gösterilmiştir.

```mermaid
erDiagram
    Clinics ||--o{ ClinicWorkingHours : "çalışma saatleri"
    Clinics ||--o{ Services : "hizmetler"
    Clinics ||--o{ Veterinarians : "hekimler"
    AspNetUsers ||--o| Veterinarians : "hekim hesabı"
    AspNetUsers ||--o{ Pets : "sahiplik"
    Veterinarians ||--o{ VeterinarianSpecialties : "uzmanlık ataması"
    Specialties ||--o{ VeterinarianSpecialties : "uzmanlık"
    Veterinarians ||--o{ VeterinarianServices : "hizmet ataması"
    Services ||--o{ VeterinarianServices : "hizmet"
    Veterinarians ||--o{ VeterinarianAvailabilities : "müsaitlik"
    Pets ||--o{ Vaccinations : "aşı geçmişi"
    Pets ||--o{ Appointments : "randevular"
    Veterinarians ||--o{ Appointments : "hekim"
    Services ||--o{ Appointments : "seçilen hizmet"
```

Bir üye birden fazla evcil hayvan kaydedebilir. Aşılar hayvana bağlıdır. Hekimlerin hizmet ve uzmanlıkları iki ayrı ara tablo üzerinden çoktan çoğa ilişkilendirilir. Randevu, hayvanı, hekimi ve hizmeti bir araya getirir. Süre ve ücret randevuya da kaydedildiği için hizmet fiyatı değiştiğinde eski randevunun tutarı korunur.

## REST API Uçları

| HTTP Metodu | Endpoint | Yetkili Rol | Açıklama |
|---|---|---|---|
| GET | /api/appointments | Üye | Randevuları listeler |
| GET | /api/appointments/{id} | Üye | Randevu detaylarını getirir |
| GET | /api/appointments/veterinarians | Üye | Hizmete uygun veterinerleri getirir |
| GET | /api/appointments/available-slots | Üye | Uygun randevu saatlerini getirir |
| GET | /api/appointments/csrf-token | Üye | Antiforgery token oluşturur |
| POST | /api/appointments | Üye | Yeni randevu oluşturur |
| GET | /api/vaccinations/{petId} | Üye | Aşı geçmişi ve aşı takvimini getirir |
| GET | /api/reports/clinic | Admin | Klinik istatistiklerini ve gelir raporlarını getirir |

### Örnek istek ve cevap

Üye oturumuyla yapılan bu istek, kullanıcının erişebildiği randevuları listeler. LINQ sorguları hayvan ve randevu durumuna göre filtreleme sağlar.

```http
GET /api/appointments HTTP/1.1
Host: localhost:7228
Accept: application/json
```

Başarılı yanıt örneği (`200 OK`). Okunabilirlik için dönen dizinin yalnızca ilk kaydı gösterilmiştir. Bu kayıtta `status: 0` talebin onay beklediğini gösterir.

```json
[
  {
    "id": 6,
    "petId": 1,
    "petName": "Pamuk",
    "veterinarianId": 1,
    "veterinarianName": "Ahmet Yılmaz",
    "serviceId": 1,
    "serviceName": "Genel Muayene",
    "startTime": "2026-12-16T10:00:00",
    "endTime": "2026-12-16T10:30:00",
    "durationMinutes": 30,
    "price": 750,
    "status": 0,
    "ownerNote": "MCP test randevusu.",
    "examinationNote": null,
    "rejectionReason": null
  }
]
```

### API Güvenliği

- ASP.NET Core Identity ile kimlik doğrulama
- Rol bazlı yetkilendirme
- Kayıt sahipliği kontrolleri
- IDOR saldırılarına karşı erişim kontrolleri
- POST isteklerinde CSRF koruması
- DTO tabanlı veri aktarımı
- Sunucu taraflı veri doğrulama
- Ortak servis katmanında randevu çakışma kontrolleri

### HTTP Durum Kodları

- 200 OK: Başarılı veri getirme işlemi
- 201 Created: Başarılı kayıt oluşturma işlemi
- 400 Bad Request: Geçersiz istek veya iş kuralı ihlali
- 401 Unauthorized: Kimlik doğrulaması yapılmamış kullanıcı
- 403 Forbidden: Yetkisiz kullanıcı rolü
- 404 Not Found: Bulunamayan veya erişim yetkisi olmayan kayıt

## Model Context Protocol (MCP) Entegrasyonu

VetCare uygulaması, yapay zekâ asistanlarının klinik sistemindeki
verilere güvenli şekilde erişebilmesi ve randevu oluşturabilmesi
için bir MCP sunucusu içermektedir.

### MCP Sunucu Bilgileri

| Özellik | Değer |
|---|---|
| Endpoint | https://localhost:7228/mcp |
| Transport | Streamable HTTP |
| Çalışma modeli | Stateless |
| Kimlik doğrulama | Bearer Token |
| Token geçerlilik süresi | 30 dakika |
| Yetkili rol | Üye |
| MCP araç sayısı | 3 |

### MCP Araçları

| Araç | Parametreler | İşlem Türü | Açıklama |
|---|---|---|---|
| asi_takvimi | hayvanAdi, hayvanId | Okuma | Hayvanın aşı geçmişini, yaklaşan ve geciken aşılarını getirir. |
| uygun_saatler | hayvanId, hizmetId, tarih | Okuma | Uygun veterinerleri ve randevu saatlerini listeler. |
| randevu_olustur | hayvanId, hizmetId, veterinerId, tarih, saat, onay, not | Yazma | Yeni randevuyu Bekliyor durumunda oluşturur. |

### MCP İstemci Bağlantısı

1. VetCare uygulaması çalıştırılır.
2. Üye hesabıyla giriş yapılır.
3. Yapay Zekâ Entegrasyonu sayfası açılır.
4. Erişim tokeni oluşturulur.
5. Node.js kurulu bir bilgisayarda ikinci bir PowerShell terminali açılır. Windows sertifika deposunu destekleyen Node.js sürümlerinde Inspector şu şekilde başlatılır.

```powershell
$env:NODE_USE_SYSTEM_CA="1"
npx -y @modelcontextprotocol/inspector
```

6. Streamable HTTP bağlantı türü seçilir.
7. MCP sunucu adresi girilir.
8. Settings → Custom Headers bölümünde `Authorization` başlığına `Bearer <erişim anahtarı>` girilir.
9. Sunucuya bağlanılır ve MCP araçları listelenir.

### Örnek MCP Araç Çağrıları

#### Aşı Takvimi Sorgulama

Araç: `asi_takvimi`

```json
{
    "hayvanAdi": "Pamuk"
}
```

#### Uygun Randevu Saatlerini Sorgulama

Araç: `uygun_saatler`

```json
{
    "hayvanId": 1,
    "hizmetId": 1,
    "tarih": "2026-12-16"
}
```

#### Randevu Oluşturma

Araç: `randevu_olustur`

```json
{
    "hayvanId": 1,
    "hizmetId": 1,
    "veterinerId": 1,
    "tarih": "2026-12-16",
    "saat": "10:00",
    "onay": true,
    "not": "MCP test randevusu."
}
```

Örnek çağrılardaki tarih ve ID değerleri test verilerine aittir.
Gerçek çağrılarda güncel tarih, uygun saat ve ilgili kullanıcıya
ait hayvan numarası kullanılmalıdır.

### MCP Güvenliği

- Bearer Token tabanlı kimlik doğrulama
- Süreli erişim tokenleri
- HTTPS bağlantısı
- Rol bazlı yetkilendirme
- Kullanıcı güvenlik damgası kontrolü
- Hesap kilidi kontrolü
- Güncel kullanıcı rolü kontrolü
- Hayvan sahipliği kontrolü
- IDOR saldırılarına karşı kayıt erişim kontrolleri
- Parametre doğrulama
- Randevu çakışma kontrolü
- DTO tabanlı veri aktarımı

Randevu oluşturma aracı kullanıcı onayını temsil eden bir parametre
içerir. Bu parametre bağımsız bir kullanıcı onay mekanizması değildir.

MCP bağlantısı yerel test ortamında süreli Bearer Token ile
gerçekleştirilir. Tam kapsamlı OAuth sunucusu kullanılmamaktadır.

### Ortak Servis Mimarisi

MVC Controller, REST API Controller ve MCP araçları aynı servis
katmanını kullanmaktadır.

- AppointmentService
- VaccinationService
- ReportService (MVC raporlama arayüzü ve REST API)

Bu mimari sayesinde iş kurallarının farklı bileşenlerde tekrar
yazılması önlenmiş ve veri tutarlılığı sağlanmıştır.

## Ekran görüntüleri

Görüntüler bölüm içinde çekim sırasına göre dizilmiştir. Uzun sonuçlar ardışık karelerde devam eder.

<details>
<summary><strong>Ana sayfa ve üyelik</strong> (3 görüntü)</summary>

![Ana sayfa ve üyelik — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194611.png)

![Ana sayfa ve üyelik — 2](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194623.png)

![Ana sayfa ve üyelik — 3](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194632.png)

</details>

<details>
<summary><strong>Yönetici paneli ve klinik işlemleri</strong> (10 görüntü)</summary>

![Yönetici paneli ve klinik işlemleri — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194701.png)

![Yönetici paneli ve klinik işlemleri — 2](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194750.png)

![Yönetici paneli ve klinik işlemleri — 3](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194801.png)

![Yönetici paneli ve klinik işlemleri — 4](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194827.png)

![Yönetici paneli ve klinik işlemleri — 5](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194838.png)

![Yönetici paneli ve klinik işlemleri — 6](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194852.png)

![Yönetici paneli ve klinik işlemleri — 7](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194913.png)

![Yönetici paneli ve klinik işlemleri — 8](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194928.png)

![Yönetici paneli ve klinik işlemleri — 9](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194942.png)

![Yönetici paneli ve klinik işlemleri — 10](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20194955.png)

</details>

<details>
<summary><strong>Üye paneli ve evcil hayvan takibi</strong> (7 görüntü)</summary>

![Üye paneli ve evcil hayvan takibi — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195050.png)

![Üye paneli ve evcil hayvan takibi — 2](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195100.png)

![Üye paneli ve evcil hayvan takibi — 3](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195117.png)

![Üye paneli ve evcil hayvan takibi — 4](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195217.png)

![Üye paneli ve evcil hayvan takibi — 5](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195230.png)

![Üye paneli ve evcil hayvan takibi — 6](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195251.png)

![Üye paneli ve evcil hayvan takibi — 7](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195306.png)

</details>

<details>
<summary><strong>Veteriner paneli ve muayeneler</strong> (4 görüntü)</summary>

![Veteriner paneli ve muayeneler — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195408.png)

![Veteriner paneli ve muayeneler — 2](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195421.png)

![Veteriner paneli ve muayeneler — 3](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195433.png)

![Veteriner paneli ve muayeneler — 4](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20195515.png)

</details>

<details>
<summary><strong>REST API · Randevu listesi</strong> (1 görüntü)</summary>

![REST API · Randevu listesi — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20200333.png)

</details>

<details>
<summary><strong>MCP Inspector · Araç çağrıları ve randevu kontrolü</strong> (11 görüntü)</summary>

İşlem sırası araçların listelenmesi, `asi_takvimi`, `uygun_saatler`, `randevu_olustur` ve üye panelinden randevu kontrolüdür.

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 1](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202130.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 2](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202228.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 3](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202239.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 4](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202244.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 5](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202319.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 6](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202323.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 7](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202328.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 8](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202331.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 9](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202427.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 10](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202432.png)

![MCP Inspector · Araç çağrıları ve randevu kontrolü — 11](docs/screenshots/Ekran%20görüntüsü%202026-12-18%20202516.png)

</details>

## Proje Geliştirme Süreci

<details>
<summary>10 günlük geliştirme günlüğü</summary>

### 1. Gün - 07.12.2026

- Geliştirme ortamı hazırlandı.
- .NET 10 SDK ve Git kurulumu gerçekleştirildi.
- ASP.NET Core MVC projesi oluşturuldu.
- ASP.NET Core Identity altyapısı eklendi.
- Projenin derleme ve çalıştırma testleri başarıyla gerçekleştirildi.
- README.md ve .gitignore dosyaları hazırlandı.

### 2. Gün - 08.12.2026

- Entity Framework Core komut satırı aracı
  10.0.15 sürümüyle projeye eklendi.
- Klinik ve klinik çalışma saatleri modelleri oluşturuldu.
- Hizmet yönetimi modeli oluşturuldu.
- Veteriner hekim ve uzmanlık modelleri oluşturuldu.
- Veteriner-hizmet ve veteriner-uzmanlık ilişkileri kuruldu.
- Veteriner müsaitlik saatleri modeli oluşturuldu.
- Evcil hayvan ve aşı kaydı modelleri oluşturuldu.
- Randevu modeli ve randevu durumları tanımlandı.
- Data Annotations ile veri doğrulama altyapısı oluşturuldu.
- ApplicationDbContext yapılandırıldı.
- Fluent API kullanılarak tablo ilişkileri tanımlandı.
- Primary Key, Foreign Key ve birleşik anahtarlar oluşturuldu.
- Benzersiz indeksler ve silme kuralları tanımlandı.
- AddVeterinaryClinicSchema migration işlemi oluşturuldu.
- SQLite veritabanı başarıyla güncellendi.
- SQLite Viewer ile 21 veritabanı tablosu doğrulandı.
- Derleme ve migration uyum testleri başarıyla tamamlandı.

### 3. Gün - 09.12.2026

- ASP.NET Core Identity yapılandırması geliştirildi.
- Admin, Veteriner ve Üye rolleri tanımlandı.
- RoleNames sınıfı ile rol isimleri merkezi hale getirildi.
- IdentitySeeder ile otomatik rol oluşturma sistemi geliştirildi.
- Proje gereksinimlerine uygun admin hesabı oluşturuldu.
- User Secrets ile admin hesap bilgileri yapılandırıldı.
- Parola güvenlik ve hesap kilitleme kuralları tanımlandı.
- Türkçe kayıt olma ve giriş yapma sayfaları oluşturuldu.
- Yeni kullanıcılara otomatik Üye rolü atanması sağlandı.
- Kullanıcı oluşturma ve rol atama işlemlerinde
  transaction kullanıldı.
- Admin, Veteriner ve Üye paneli altyapıları oluşturuldu.
- Rol bazlı yetkilendirme uygulandı.
- Giriş sonrası otomatik panel yönlendirmesi eklendi.
- Güvenli yerel URL yönlendirme kontrolü uygulandı.
- Kullanıcı menüsü Türkçeleştirildi.
- 403 Erişim Reddedildi sayfası oluşturuldu.
- İstemci ve sunucu tarafı form doğrulama altyapısı eklendi.
- Giriş, kayıt, çıkış ve yetkisiz erişim testleri yapıldı.

### 4. Gün - 10.12.2026

- Klinik bilgileri oluşturma ve güncelleme sistemi geliştirildi.
- Klinik çalışma saatleri yönetim ekranı oluşturuldu.
- Haftalık açılış, kapanış ve kapalı gün tanımlamaları eklendi.
- Hizmet yönetimi için CRUD işlemleri geliştirildi.
- Hizmet süreleri, ücretleri ve aktiflik durumları tanımlandı.
- Uzmanlık alanları yönetim sistemi geliştirildi.
- Veteriner hekim yönetimi için CRUD işlemleri oluşturuldu.
- ASP.NET Core Identity ile veteriner hesapları oluşturuldu.
- Veteriner hesaplarına otomatik rol ataması yapıldı.
- Veterinerlere birden fazla uzmanlık ve hizmet atanması sağlandı.
- Kullanıcı ve veteriner kayıtlarında transaction kullanıldı.
- Veteriner müsaitlik saatleri yönetim sistemi oluşturuldu.
- AvailabilityRules ortak yardımcı sınıfı geliştirildi.
- Müsaitlik saatlerinin çakışması engellendi.
- Klinik çalışma saatleri ile veteriner müsaitlik uyumu kontrol edildi.
- İlişkili kayıtların silinmesine karşı güvenlik kontrolleri eklendi.
- ViewModel sınıfları oluşturuldu.
- İstemci ve sunucu tarafı validation işlemleri uygulandı.
- Admin paneline yönetim ekranlarının bağlantıları eklendi.
- Örnek klinik, hizmet, uzmanlık ve veteriner kayıtları oluşturuldu.
- CRUD, veteriner giriş ve yetkilendirme testleri gerçekleştirildi.

### 5. Gün - 11.12.2026

- Evcil hayvan yönetimi için CRUD işlemleri geliştirildi.
- Evcil hayvanların türü, ırkı, doğum tarihi, kilosu ve cinsiyet bilgileri tutuldu.
- Doğum tarihinden otomatik yaş hesaplama işlemi eklendi.
- Kullanıcıya özel evcil hayvan listeleme sistemi geliştirildi.
- IDOR saldırılarına karşı kayıt sahipliği kontrolleri uygulandı.
- Evcil hayvan fotoğrafı yükleme sistemi oluşturuldu.
- SkiaSharp kütüphanesi projeye entegre edildi.
- Fotoğraf boyutu, uzantısı, içeriği ve çözünürlüğü kontrol edildi.
- Fotoğrafların yeniden JPEG formatında kodlanması sağlandı.
- Fotoğraflar wwwroot dışında güvenli bir klasörde saklandı.
- Fotoğraf önizleme, değiştirme ve kaldırma işlemleri geliştirildi.
- Fotoğraflara erişim için kullanıcı sahipliği kontrolü uygulandı.
- Yerel fotoğraf dosyaları Git kapsamı dışında bırakıldı.
- Aşı kayıtları yönetimi için CRUD işlemleri geliştirildi.
- VaccinationService ortak servis sınıfı oluşturuldu.
- Aşı tarihi ve sonraki doz tarihi kontrolleri uygulandı.
- Yaklaşan, geciken ve geçmiş aşı kayıtlarının hesaplanması sağlandı.
- Aşı kayıtları için rol bazlı yetkilendirme geliştirildi.
- Veterinerlerin hasta erişimi randevu ilişkisine bağlandı.
- Üyelerin yalnızca kendi hayvanlarının aşı geçmişini görüntülemesi sağlandı.
- İlişkili aşı kaydı bulunan hayvanların silinmesi engellendi.
- Admin, Üye ve Veteriner paneli bağlantıları güncellendi.
- İstemci ve sunucu tarafı validation işlemleri uygulandı.
- Örnek evcil hayvan ve aşı kayıtları oluşturuldu.
- CRUD, fotoğraf yükleme ve IDOR güvenlik testleri gerçekleştirildi.

### 6. Gün - 12.12.2026

- AppointmentRules ortak yardımcı sınıfı oluşturuldu.
- AppointmentService ortak servis katmanı geliştirildi.
- Evcil hayvan, hizmet ve veteriner seçim sistemi oluşturuldu.
- Hizmete uygun aktif veterinerlerin filtrelenmesi sağlandı.
- Hizmet süresi ve ücretinin otomatik gösterilmesi sağlandı.
- JavaScript ve Fetch API ile dinamik veri aktarımı gerçekleştirildi.
- Otomatik uygun randevu saati hesaplama algoritması geliştirildi.
- Randevu saatleri 15 dakikalık aralıklarla oluşturuldu.
- Klinik çalışma saatleri ve veteriner müsaitlikleri kontrol edildi.
- Hizmet süresine göre randevu çakışmaları engellendi.
- Aynı hayvanın eş zamanlı randevu alması engellendi.
- Transaction kullanılarak güvenli randevu kayıt altyapısı oluşturuldu.
- Randevu oluşturma ve listeleme işlemleri geliştirildi.
- Randevu detay sayfası oluşturuldu.
- Randevu güncelleme işlemleri geliştirildi.
- Randevunun kendisiyle çakışması engellendi.
- Randevu iptal ve kalıcı silme işlemleri geliştirildi.
- İptal edilen randevuların saatleri yeniden kullanılabilir hale getirildi.
- Randevu işlemlerinde kayıt sahipliği kontrolleri uygulandı.
- Üye paneline randevu yönetimi bağlantısı eklendi.
- Randevu oluşturma, güncelleme, çakışma, iptal ve silme testleri gerçekleştirildi.

### 7. Gün - 13.12.2026

- Admin ve veteriner randevu yönetim sistemi geliştirildi.
- Randevu onaylama ve reddetme işlemleri oluşturuldu.
- Reddedilen randevular için ret nedeni kaydedilmesi sağlandı.
- Randevu durumuna göre filtreleme sistemi geliştirildi.
- Veterinerlerin yalnızca kendilerine ait randevulara erişmesi sağlandı.
- Randevu onayından önce müsaitlik ve çakışma kontrolleri uygulandı.
- AppointmentProtection ortak yardımcı sınıfı oluşturuldu.
- Mevcut randevuların veteriner müsaitlik değişikliklerinden korunması sağlandı.
- Randevusu bulunan veterinerlerin pasif yapılması engellendi.
- Mevcut randevulara ait hizmet atamalarının kaldırılması engellendi.
- Klinik çalışma saatleri değişikliklerine karşı randevu koruması geliştirildi.
- Aktif randevusu bulunan hizmetlerin pasif yapılması engellendi.
- Mevcut randevuların ücret ve süre bilgilerinin korunması sağlandı.
- Veteriner kontrol paneli yeniden tasarlandı.
- LINQ kullanılarak dinamik hasta ve randevu istatistikleri oluşturuldu.
- Günlük randevu listeleme sistemi geliştirildi.
- VeterinarianDashboardViewModel sınıfı oluşturuldu.
- PatientDetailsViewModel sınıfı oluşturuldu.
- Veteriner hasta takip sistemi geliştirildi.
- Hasta adı, türü ve ırkına göre arama özelliği eklendi.
- Türkçe karakter destekli büyük-küçük harf duyarsız arama uygulandı.
- Hasta detay ve muayene geçmişi sayfaları oluşturuldu.
- Veteriner muayene notu oluşturma ve düzenleme sistemi geliştirildi.
- Randevuların tamamlandı durumuna getirilmesi sağlandı.
- Muayene işlemleri için rol ve kayıt sahipliği kontrolleri uygulandı.
- Üyelerin kendi hayvanlarına ait muayene geçmişlerini görüntülemesi sağlandı.
- Hayvana göre muayene geçmişi filtreleme özelliği eklendi.
- Evcil hayvan detay sayfasına muayene geçmişi bağlantısı eklendi.
- Üye ve veteriner panellerindeki buton yerleşimleri düzenlendi.
- Randevu, hasta, muayene ve yetkilendirme testleri gerçekleştirildi.

### 8. Gün - 14.12.2026

- REST API altyapısı oluşturuldu.
- API Controller sınıfları ayrı bir klasörde düzenlendi.
- Entity yerine DTO kullanılarak güvenli veri aktarımı sağlandı.
- Randevu listeleme ve detay API uçları oluşturuldu.
- Evcil hayvana ve randevu durumuna göre LINQ filtreleme uygulandı.
- Randevu sahipliği sorgusu ortak servis katmanına taşındı.
- Hizmete uygun veterinerleri listeleyen REST API geliştirildi.
- Veteriner listeleme işlemleri ortak servis katmanında birleştirildi.
- Uygun randevu saatlerini getiren REST API oluşturuldu.
- REST API üzerinden yeni randevu oluşturulması sağlandı.
- Randevu oluşturma işlemlerinde mevcut iş kuralları kullanıldı.
- HTTP 201 Created ve Location başlığı desteği sağlandı.
- API istekleri için veri doğrulama kontrolleri uygulandı.
- POST istekleri için CSRF koruması oluşturuldu.
- API uçlarına rol ve kayıt sahipliği kontrolleri eklendi.
- Aşı geçmişi ve aşı takvimi REST API uçları oluşturuldu.
- Yaklaşan ve geciken aşıların listelenmesi sağlandı.
- Ortak aşı takvimi servis metodu geliştirildi.
- ClinicReportDto ve ilgili rapor DTO sınıfları oluşturuldu.
- ReportService ortak raporlama servisi geliştirildi.
- LINQ ile filtreleme, gruplama, sıralama ve toplama işlemleri uygulandı.
- Tamamlanan randevular üzerinden klinik gelir raporu oluşturuldu.
- Hizmet ve veteriner bazlı istatistikler geliştirildi.
- Aylık gelir ve randevu durum grafikleri oluşturuldu.
- Tarih aralığına göre rapor filtreleme özelliği eklendi.
- Admin raporlama paneli REST API ile entegre edildi.
- JavaScript Fetch API kullanılarak dinamik veri aktarımı sağlandı.
- Grafikler Bootstrap ve JavaScript kullanılarak oluşturuldu.
- HTTP durum kodları ve API yetkilendirme testleri gerçekleştirildi.
- API üzerinden randevu oluşturma ve çakışma testleri yapıldı.
- NuGet paketlerindeki güvenlik uyarısı giderildi.
- Microsoft ASP.NET Core ve Entity Framework Core paketleri güncellendi.
- .NET SDK ve Entity Framework CLI güncellendi.
- Veritabanı modelinde yeni migration gerektiren değişiklik olmadığı doğrulandı.
- Paket güncellemelerinden sonra genel sistem testleri gerçekleştirildi.

### 9. Gün - 15.12.2026

- Model Context Protocol (MCP) entegrasyonu gerçekleştirildi.
- Resmî ModelContextProtocol.AspNetCore SDK paketi projeye eklendi.
- Streamable HTTP tabanlı MCP sunucusu oluşturuldu.
- Stateless MCP çalışma modeli yapılandırıldı.
- MCP için ayrı Bearer Token kimlik doğrulama sistemi geliştirildi.
- 30 dakika geçerli erişim tokeni oluşturma mekanizması eklendi.
- MCP erişimine özel rol bazlı yetkilendirme politikası oluşturuldu.
- Kullanıcı güvenlik damgası, hesap kilidi ve güncel rol kontrolleri uygulandı.
- Üyelere özel yapay zekâ entegrasyonu sayfası oluşturuldu.
- MCP token oluşturma işlemlerinde CSRF koruması uygulandı.
- asi_takvimi MCP aracı geliştirildi.
- Hayvan adı ve ID numarasına göre aşı takvimi sorgulama sağlandı.
- Türkçe karakter destekli hayvan adı karşılaştırması uygulandı.
- uygun_saatler MCP aracı geliştirildi.
- Hizmete ve tarihe göre uygun veterinerlerin ve saatlerin listelenmesi sağlandı.
- randevu_olustur MCP aracı geliştirildi.
- MCP üzerinden Bekliyor durumunda yeni randevu oluşturulması sağlandı.
- MCP işlemlerinde DTO tabanlı veri aktarımı uygulandı.
- MVC, REST API ve MCP ortak servis katmanına bağlandı.
- Mevcut randevu çakışma ve müsaitlik kuralları MCP araçlarında kullanıldı.
- MCP araçlarına parametre doğrulama kontrolleri eklendi.
- Hayvan sahipliği ve yetkisiz kayıt erişimi kontrolleri uygulandı.
- Node.js ve MCP Inspector test ortamı hazırlandı.
- Üç MCP aracı MCP Inspector üzerinden çalıştırıldı.
- MCP üzerinden oluşturulan randevular MVC, REST API ve veritabanında doğrulandı.
- Randevu çakışma ve geçersiz parametre testleri gerçekleştirildi.
- Farklı üye hesaplarıyla kayıt sahipliği testleri gerçekleştirildi.
- Geçersiz token ve tokensiz bağlantı testleri yapıldı.
- Geçici test randevuları temizlendi.

### 10. Gün - 18.12.2026

- Ana sayfa, gezinme menüsü, giriş ve kayıt formları yenilendi.
- Yönetici, üye ve veteriner panelleri düzenlendi.
- ER diyagramı, örnek REST API isteği ve cevabı rapora eklendi.
- Web uygulaması ve MCP Inspector görüntüleri işlem sırasına göre gruplandı.

</details>
