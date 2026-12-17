# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b241210026 |
| **Adı Soyadı** | Tunahan Teber |
| **Ders / Grup** | Web Programlama – 1. Öğretim A Grubu |
| **GitHub** | https://github.com/tunahanteber/VeterinerKlinigi |

---

## İçindekiler

1. [Projenin Tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan Teknolojiler](#2-kullanılan-teknolojiler)
3. [Roller ve Hazır Hesaplar](#3-roller-ve-hazır-hesaplar)
4. [Mimari: Tek Servis Katmanı](#4-mimari-tek-servis-katmanı)
5. [Veritabanı Modeli (ER Diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [İş Kuralları](#6-iş-kuralları)
7. [Ekran Görüntüleri](#7-ekran-görüntüleri)
8. [REST API](#8-rest-api)
9. [Yapay Zekâ Entegrasyonu: MCP Sunucusu](#9-yapay-zekâ-entegrasyonu-mcp-sunucusu)
10. [Güvenlik](#10-güvenlik)
11. [Kurulum ve Çalıştırma](#11-kurulum-ve-çalıştırma)

---

## 1. Projenin Tanıtımı

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) kapsamında **ASP.NET Core MVC (.NET 10)** ile geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Örnek klinik olarak *Pati Dostu Veteriner Kliniği* kullanılmıştır.

Sistem; kliniğin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve çalışma saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir. Uygulama ayrıca kendi işlevlerini **bir yapay zekâ asistanının çağırabileceği araçlar** olarak sunan bir **MCP (Model Context Protocol) sunucusu** içerir. Böylece hayvan sahibi bir yapay zekâ asistanına *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorduğunda asistan cevabı doğrudan bu uygulamanın veritabanından alır.

**Başlıca özellikler**

- **Klinik tanımları:** Kliniğin haftalık çalışma saatleri; hizmetlerin süre ve ücretleri (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım, mikroçip vb.).
- **Veteriner hekimler:** Uzmanlık alanları (çoka-çok), verebildiği hizmetler (çoka-çok) ve gün bazında müsaitlik saatleri.
- **Hayvan sahipleri:** Kayıt olup birden fazla evcil hayvan ekleyebilir (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf).
- **Aşı kayıtları ve muayene notları:** Aşı adı, yapıldığı tarih ve sonraki doz tarihi tutulur; yaklaşan ve geciken aşılar renkli olarak gösterilir. Hekim, tamamlanan randevuya teşhis/tedavi/öneri içeren muayene notu yazar.
- **Randevu sistemi:** Üye; hayvanını, hizmeti, hekimi ve tarihi seçer. Uygun saatler **AJAX** ile hekimin müsaitliği ve hizmet süresine göre hesaplanır. Çakışma varsa nedeni açıklanır. Randevu *Bekliyor* durumunda oluşur; Admin veya ilgili hekim onaylar ya da gerekçe yazarak reddeder.
- **REST API:** LINQ ile filtreleme yapan, DTO döndüren ve doğru HTTP durum kodlarını kullanan uç noktalar; Swagger arayüzü.
- **MCP sunucusu:** 5 araç (biri veri yazar); anahtar ile korunur ve yalnızca anahtar sahibinin verisini döndürür.
- **Admin paneli:** Klinik, hizmet, uzmanlık ve veteriner için tam CRUD; tüm randevuların yönetimi.
- **Türkçe arayüz:** tr-TR kültürü (virgüllü ondalık, gg.aa.yyyy tarih), Türkçe doğrulama ve Identity hata mesajları, Türkçe 404/403 sayfası.

## 2. Kullanılan Teknolojiler

| Alan | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC, .NET 10 (LTS), C# |
| Veritabanı | SQL Server (LocalDB), Entity Framework Core (Code First, Migration), LINQ |
| Kimlik / Yetki | ASP.NET Core Identity, rol tabanlı yetkilendirme |
| API | ASP.NET Core Web API (`[ApiController]`), ProblemDetails, Swashbuckle (Swagger) |
| Yapay zekâ | ModelContextProtocol.AspNetCore 2.4.1 (resmî MCP C# SDK) |
| Arayüz | Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery (AJAX), jQuery Validation |

## 3. Roller ve Hazır Hesaplar

Uygulama ilk çalıştığında roller ve örnek veriler otomatik oluşturulur (`Data/VeriTohumlama.cs`).

| Rol | E-posta | Şifre | Yetkiler |
|---|---|---|---|
| **Admin** | b241210026@sakarya.edu.tr | sau | Klinik, hizmet, uzmanlık, veteriner CRUD; tüm randevuları onaylama/reddetme; ciro raporu |
| **Veteriner** | ayse.yilmaz@patidostu.com | 123 | Yalnızca kendi randevularını görür, onaylar/reddeder, muayene notu yazar |
| **Veteriner** | mehmet.kaya@patidostu.com | 123 | 〃 |
| **Veteriner** | zeynep.demir@patidostu.com | 123 | 〃 |
| **Üye** | uye@test.com | 123 | Kendi evcil hayvanları, aşı kayıtları ve randevuları; MCP erişim anahtarı |

Örnek üye *Ali Demir*'in iki hayvanı vardır: **Pamuk** (Van Kedisi) ve **Karabaş** (Kangal). Yeni üyeler **Kayıt Ol** sayfasından kendileri hesap açabilir ve otomatik olarak *Üye* rolü alır.

## 4. Mimari: Tek Servis Katmanı

İş kuralları (çakışma kontrolü, uygun saat hesabı, onay/red, aşı takvimi, raporlar) yalnızca **servis katmanında** yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır; böylece kurallar tek bir yerde tutulur.

```mermaid
flowchart LR
    A[MVC Controller'lar<br/>Razor sayfaları] --> S
    B[REST API<br/>/api/...] --> S
    C[MCP araçları<br/>/mcp] --> S
    S[Servis Katmanı<br/>RandevuService · AsiService · RaporService] --> D[(ApplicationDbContext<br/>EF Core → SQL Server)]
```

| Klasör | İçerik |
|---|---|
| `Models` | Varlık sınıfları, enum'lar, ViewModel'ler |
| `Data` | DbContext, başlangıç verileri (HasData + tohumlama), Türkçe Identity hataları |
| `Services` | `RandevuService`, `AsiService`, `RaporService` (iş kuralları) |
| `Dtos` | API ve MCP'nin döndürdüğü veri transfer nesneleri |
| `Controllers` | Üye/hekim sayfaları; `Controllers/Api` altında REST API |
| `Areas/Admin` | Yönetim paneli |
| `Mcp` | MCP araçları ve anahtar doğrulayıcı |

## 5. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    KLINIK ||--o{ KLINIK_CALISMA_SAATI : "çalışma saatleri"
    KLINIK ||--o{ HIZMET : sunar
    KLINIK ||--o{ VETERINER : "çalışır"
    VETERINER }o--o{ UZMANLIK : "VeterinerUzmanliklari"
    VETERINER }o--o{ HIZMET : "VeterinerHizmetleri"
    VETERINER ||--o{ MUSAITLIK_SAATI : "müsaitlik"
    KULLANICI |o--o| VETERINER : "hekim hesabı"
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : alır
    VETERINER ||--o{ RANDEVU : yürütür
    HIZMET ||--o{ RANDEVU : "için"
    RANDEVU ||--o| MUAYENE_NOTU : "sonucu"

    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
    }
    KLINIK_CALISMA_SAATI {
        int Id PK
        int KlinikId FK
        DayOfWeek Gun
        TimeOnly AcilisSaati
        TimeOnly KapanisSaati
        bool KapaliMi
    }
    HIZMET {
        int Id PK
        int KlinikId FK
        string Ad
        int SureDakika
        decimal Ucret
        bool AktifMi
    }
    UZMANLIK {
        int Id PK
        string Ad
    }
    VETERINER {
        int Id PK
        int KlinikId FK
        string KullaniciId FK "AspNetUsers, benzersiz"
        string Unvan
        string Ad
        string Soyad
    }
    MUSAITLIK_SAATI {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeOnly BaslangicSaati
        TimeOnly BitisSaati
    }
    KULLANICI {
        string Id PK "AspNetUsers (Identity)"
        string Ad
        string Soyad
        string Email
        string McpAnahtarOzeti "SHA-256 özeti"
    }
    EVCIL_HAYVAN {
        int Id PK
        string SahipId FK
        string Ad
        HayvanTuru Tur
        string Irk
        DateOnly DogumTarihi
        decimal Kilo
        string FotografYolu
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        DateOnly YapilmaTarihi
        DateOnly SonrakiDozTarihi
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime BaslangicZamani
        DateTime BitisZamani
        int SureDakika "anlık kopya"
        decimal Ucret "anlık kopya"
        RandevuDurumu Durum
        string RedNedeni
    }
    MUAYENE_NOTU {
        int Id PK
        int RandevuId FK "benzersiz (1-1)"
        string Teshis
        string Tedavi
        string Oneriler
    }
```

**Model hakkında notlar**

- Hekim–uzmanlık ve hekim–hizmet ilişkileri çoka-çoktur; EF Core ara tabloları (`VeterinerUzmanliklari`, `VeterinerHizmetleri`) otomatik oluşturur.
- Randevu oluşturulurken hizmetin **süresi ve ücreti randevuya kopyalanır**. Sonradan hizmet fiyatı değişse bile geçmiş randevuların ücreti ve ciro raporu bozulmaz.
- Silme davranışları bilinçli seçilmiştir: hayvan silinince aşı kayıtları ve randevuları da silinir (Cascade); randevusu olan hekim veya hizmet silinemez (Restrict).
- `RandevuDurumu`: Bekliyor, Onaylandı, Reddedildi, Tamamlandı, İptal Edildi.
- Kullanıcı tabloları ASP.NET Core Identity'den gelir (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles` …).

## 6. İş Kuralları

**Uygun saat hesabı ve çakışma kontrolü** (`Services/RandevuService.cs`)

1. Hekim seçilen hizmeti verebiliyor olmalıdır.
2. Randevu, hem kliniğin o günkü çalışma saatleri hem de hekimin müsaitlik saatleri içinde kalmalıdır (iki aralığın kesişimi).
3. Randevunun bitişi = başlangıç + **hizmet süresi**. Örneğin 90 dakikalık kısırlaştırma, mesai bitimine 90 dakikadan az kala başlayamaz.
4. Hekimin *Bekliyor* veya *Onaylandı* durumundaki başka bir randevusuyla zaman aralığı kesişemez: `mevcut.Başlangıç < yeni.Bitiş && mevcut.Bitiş > yeni.Başlangıç`.
5. Aynı hayvanın aynı saatte başka bir randevusu olamaz; geçmiş bir zamana randevu alınamaz. Saatler 15 dakikalık adımlarla önerilir.

Kural ihlalinde kullanıcıya nedeni açıklanır; örneğin *"Vet. Hek. Ayşe Yılmaz bu saatte dolu: 10:00 - 10:30 arasında başka bir randevusu var. 'Genel Muayene' 30 dakika sürdüğü için 10:15 - 10:45 aralığının tamamen boş olması gerekir."*

**Onay akışı:** Randevu *Bekliyor* olarak oluşur → Admin veya ilgili hekim **onaylar** ya da gerekçe yazarak **reddeder** → muayeneden sonra hekim randevuyu **tamamlar** ve muayene notu yazar. Üye, bekleyen randevusunu iptal edebilir.

## 7. Ekran Görüntüleri

### Ana sayfa
![Ana sayfa](docs/ekran/00-ana-sayfa.png)

### Giriş sayfası
![Giriş sayfası](docs/ekran/01-giris.png)

### Admin paneli
![Admin paneli](docs/ekran/02-admin-panel.png)

### Admin: hizmet ekleme ve Türkçe doğrulama mesajları
![Hizmet formu doğrulama](docs/ekran/03-admin-hizmet-dogrulama.png)

### Müsait saatler (hizmet + tarih → uygun hekimler ve boş saatler)
![Müsait saatler](docs/ekran/04-musait-saatler.png)

### Evcil hayvan detayı ve aşı takvimi
![Pamuk - aşı takvimi](docs/ekran/05-evcil-hayvan-detay.png)

### Randevu alma: AJAX ile boş saatler ve çakışma uyarısı
![Randevu alma ve çakışma uyarısı](docs/ekran/06-randevu-cakisma-uyarisi.png)

### Üyenin randevuları
![Randevularım](docs/ekran/07-randevularim.png)

### Hekim paneli: onay / red
![Hekim randevuları](docs/ekran/08-randevu-yonetimi-hekim.png)

### Admin: tüm randevular
![Tüm randevular](docs/ekran/08b-tum-randevular-admin.png)

### Muayene notu
![Muayene notu](docs/ekran/08c-muayene-notu.png)

### Türkçe 404 sayfası
![404 sayfası](docs/ekran/09-hata-404.png)

## 8. REST API

Tüm uçlar `/api` altındadır, **DTO** döndürür ve filtrelemeyi **LINQ** ile yapar. Geliştirme ortamında Swagger arayüzü `https://localhost:7138/swagger` adresindedir. Hatalar `ProblemDetails` (RFC 7807) biçiminde döner.

![Swagger](docs/ekran/10-swagger.png)

| Yöntem | Uç nokta | Açıklama | Yetki | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler?sadeceAktif=true` | Hizmetleri listeler | Herkes | 200 |
| GET | `/api/hizmetler/{id}` | Tek hizmet | Herkes | 200, 404 |
| GET | `/api/veterinerler?hizmetId=3&uzmanlik=Cerrahi` | Hekimleri hizmete veya uzmanlığa göre filtreler | Herkes | 200 |
| GET | `/api/veterinerler/{id}` | Hekim detayı ve müsaitlik saatleri | Herkes | 200, 404 |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21` | O gün seçilen hizmet için uygun hekimler ve boş saatler | Herkes | 200, 400 |
| GET | `/api/evcilhayvanlar` | Giriş yapan üyenin hayvanları | Üye | 200, 401 |
| GET | `/api/evcilhayvanlar/{id}/asi-takvimi` | Hayvanın geçmiş ve yaklaşan aşıları | Üye (sahibi) | 200, 401, 404 |
| GET | `/api/randevular?durum=Bekliyor&tarih=2026-12-21` | Randevular (üye: kendi; hekim: kendi; admin: tümü) | Giriş | 200, 401 |
| GET | `/api/randevular/{id}` | Tek randevu | Giriş (yetkili) | 200, 401, 404 |
| POST | `/api/randevular` | Randevu talebi oluşturur (*Bekliyor*) | Üye | 201, 400, 401, 403 |
| GET | `/api/raporlar/hizmet-ciro?baslangic=2026-12-01&bitis=2026-12-31` | Hizmet bazında randevu sayısı ve ciro (GroupBy) | Admin | 200, 400, 401, 403 |

Başka bir kullanıcıya ait kayıt istendiğinde kaydın varlığını sızdırmamak için **404** döner.

### Örnek istek: randevu oluşturma (201 Created)

```http
POST /api/randevular
Content-Type: application/json
Cookie: .AspNetCore.Identity.Application=...   (uye@test.com ile giriş yapılmış)

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangic": "2026-12-14T11:30:00",
  "sahipNotu": "API testi"
}
```

```http
HTTP/1.1 201 Created
Location: https://localhost:7138/api/randevular/4
Content-Type: application/json

{
  "id": 4,
  "baslangicZamani": "2026-12-14T11:30:00",
  "bitisZamani": "2026-12-14T12:00:00",
  "durum": "Bekliyor",
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "veterinerId": 1,
  "veterinerAdi": "Vet. Hek. Ayşe Yılmaz",
  "sureDakika": 30,
  "ucret": 750.00,
  "sahipNotu": "API testi",
  "redNedeni": null,
  "muayeneNotuVarMi": false
}
```

![API 201 cevabı](docs/ekran/11-api-201.png)

### Örnek hata: aynı saate ikinci randevu (400 Bad Request)

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Randevu oluşturulamadı",
  "status": 400,
  "detail": "Vet. Hek. Ayşe Yılmaz bu saatte dolu: 11:00 - 11:30 arasında başka bir randevusu var. 'Genel Muayene' 30 dakika sürdüğü için 11:00 - 11:30 aralığının tamamen boş olması gerekir."
}
```

![API 400 cevabı](docs/ekran/12-api-400.png)

### Diğer örnekler

Hizmete göre hekim filtreleme (`GET /api/veterinerler?hizmetId=3` → yalnızca kısırlaştırma yapan hekim, 200):

![Veteriner filtreleme](docs/ekran/12d-api-veteriner-filtre.png)

Hizmet bazında ciro raporu, admin ile (200) ve üye ile (403):

![Ciro raporu](docs/ekran/12c-api-hizmet-ciro.png)

![403 Forbidden](docs/ekran/12b-api-403.png)

## 9. Yapay Zekâ Entegrasyonu: MCP Sunucusu

Uygulama, **Model Context Protocol** üzerinden işlevlerini bir yapay zekâ asistanına (Claude Desktop, VS Code / Visual Studio Copilot, MCP Inspector vb.) **araç** olarak sunar. Asistan sitenin içinde değildir: kullanıcı kendi asistanına soru sorar, asistan gerektiğinde bu uygulamanın `/mcp` ucundaki araçları çağırır ve cevabı uygulamanın veritabanından alır.

- **Paket:** `ModelContextProtocol.AspNetCore` (resmî C# SDK), Streamable HTTP taşıması
- **Uç nokta:** `https://localhost:7138/mcp`
- **Kod:** `Mcp/KlinikAraclari.cs`; araçlar MVC ve API ile **aynı servisleri** (`IRandevuService`, `IAsiService`) kullanır.

### Araçlar

| Araç | Parametreler | Ne yapar | Tür |
|---|---|---|---|
| `hizmetleri_listele` | – | Aktif hizmetleri (id, ad, süre, ücret) listeler | Okuma |
| `evcil_hayvanlarim` | – | Anahtar sahibinin evcil hayvanlarını listeler | Okuma |
| `uygun_saatler` | `hizmetId`, `tarih` (yyyy-MM-dd) | O gün boş olan hekimleri ve saatleri listeler | Okuma |
| `asi_takvimi` | `hayvanAdi` | Hayvanın geçmiş ve yaklaşan aşılarını, sıradaki aşıyı ve kalan günü döner | Okuma |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `sahipNotu?` | *Bekliyor* durumunda randevu oluşturur; çakışma varsa nedenini açıklar | **Yazma** |

### Yetkilendirme

1. Üye siteye giriş yapar ve menüdeki **Yapay Zekâ Asistanı** sayfasından kişisel bir **MCP erişim anahtarı** oluşturur. Anahtar yalnızca bir kez gösterilir; veritabanında açık hâli değil, **SHA-256 özeti** saklanır.
2. Asistan her istekte anahtarı `Authorization: Bearer <anahtar>` başlığıyla gönderir.
3. `McpAnahtarDogrulayici` anahtarı doğrular ve isteği o üyenin kimliğiyle çalıştırır. Araçlar yalnızca **bu üyenin** hayvanlarını ve randevularını görür; başka bir üyenin hayvan adı sorulursa "bulunamadı" döner.
4. Anahtarsız veya geçersiz anahtarlı istekler **401 Unauthorized** alır. Üye anahtarını istediği zaman iptal edebilir ya da yenileyebilir.

![MCP erişim anahtarı sayfası](docs/ekran/13-mcp-anahtar.png)

### MCP istemcisine bağlı sunucu ve araçlar (Visual Studio 2026)

Sunucu, Visual Studio'nun yapay zekâ istemcisine bağlanmış ve 5 aracın tamamı listelenmiştir:

![MCP sunucuları](docs/ekran/13d-mcp-sunucular.png)

![MCP araçları](docs/ekran/13b-mcp-araclar.png)

### MCP istemcisinden çağrı (Claude): "Pamuk'un bir sonraki aşısı ne zaman?"

Claude soruyu `asi_takvimi` aracıyla cevaplar; cevap (İç Parazit, 20.12.2026) uygulamanın veritabanından gelir:

![Claude - aşı takvimi](docs/ekran/14-mcp-asi-takvimi.png)

Araç satırı açıldığında, uygulamanın döndürdüğü veri (sıradaki aşı alanı) görülür:

![Claude - aşı takvimi aracı çıktısı](docs/ekran/14b-mcp-asi-takvimi-detay.png)

### Veri yazan araç (Claude): randevu oluşturma

Claude önce `uygun_saatler` ile boş saati kontrol eder, sonra `randevu_olustur` ile *Bekliyor* durumunda randevu yazar:

![Claude - randevu oluşturma](docs/ekran/15-mcp-randevu-olustur.png)

### Çakışma nedenini açıklama

Aynı saate ikinci randevu istendiğinde servis katmanındaki çakışma kuralı devreye girer ve neden açıklanır:

![Claude - çakışma](docs/ekran/16-mcp-cakisma.png)

### Protokol düzeyinde test ve yetkilendirme (PowerShell)

`tools/list` isteği 5 aracı döndürür; `tools/call` ile `asi_takvimi` çağrılır:

![tools/list](docs/ekran/13a-mcp-tools-list.png)

![tools/call asi_takvimi](docs/ekran/13c-mcp-powershell-asi-takvimi.png)

Anahtarsız istek reddedilir (**401 Unauthorized**):

![MCP 401](docs/ekran/17-mcp-401.png)

### Bir istemciye bağlama örneği

Visual Studio / VS Code (`.mcp.json`, kullanıcı klasöründe; **depoya eklenmez**):

```json
{
  "servers": {
    "veteriner-klinigi": {
      "type": "http",
      "url": "https://localhost:7138/mcp",
      "headers": { "Authorization": "Bearer <MCP_ERISIM_ANAHTARI>" }
    }
  }
}
```

## 10. Güvenlik

- **Yetkilendirme:** Rol tabanlı `[Authorize(Roles = ...)]`; admin paneli `Admin` alanında ve yalnızca Admin rolüne açık.
- **IDOR koruması:** Üye ve hekim sorguları her zaman sahiplik filtresiyle yapılır. Başka bir kullanıcıya ait kayda adres çubuğundan erişilmeye çalışıldığında (ör. `/EvcilHayvanlar/Edit/1`) **404** döner.
- **Doğrulama:** DataAnnotations ile hem istemci (jQuery Validation) hem sunucu tarafında; Türkçe hata mesajları.
- **CSRF:** Tüm POST formlarında `[ValidateAntiForgeryToken]`.
- **Dosya yükleme:** Yalnızca jpg/png/webp, en fazla 2 MB, rastgele dosya adı; yüklenen fotoğraflar `.gitignore` ile depoya alınmaz.
- **Gizli bilgiler:** Bağlantı dizesi Windows kimlik doğrulaması kullanır (parola yok). MCP anahtarları depoda bulunmaz, veritabanında yalnızca özetleri tutulur.
- **API:** Yetkisiz API isteklerinde giriş sayfasına yönlendirme yerine 401/403 döner.

## 11. Kurulum ve Çalıştırma

**Gereksinimler:** Visual Studio 2026 (ASP.NET ve web geliştirme iş yükü), .NET 10 SDK, SQL Server Express LocalDB.

1. Depoyu klonlayın: `git clone https://github.com/tunahanteber/VeterinerKlinigi.git`
2. `VeterinerKlinigi.slnx` dosyasını Visual Studio ile açın.
3. **F5** ile çalıştırın. Uygulama açılışta migration'ları uygular ve örnek verileri oluşturur; ayrıca `Update-Database` çalıştırmak gerekmez.
4. Tarayıcıda `https://localhost:7138` açılır. Hazır hesaplar [Roller](#3-roller-ve-hazır-hesaplar) bölümündedir.
5. REST API için: `https://localhost:7138/swagger`
6. MCP için: `uye@test.com` ile giriş yapın → **Yapay Zekâ Asistanı** → anahtar oluşturun → anahtarı MCP istemcinizin ayarına ekleyin.
