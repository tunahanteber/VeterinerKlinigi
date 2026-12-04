# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Öğrenci No** | b241210026 |
| **Adı Soyadı** | Tunahan Teber |
| **Ders / Grup** | Web Programlama – 1. Öğretim A Grubu |
| **GitHub** | https://github.com/tunahanteber/VeterinerKlinigi |

## Proje Hakkında

Bu proje, Sakarya Üniversitesi Web Programlama dersi (2026-2027 Güz) kapsamında ASP.NET Core MVC (.NET 10) ile geliştirilen bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Sistemin temel özellikleri:

- Kliniğin çalışma saatleri ve sunduğu hizmetlerin (muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım vb.) süre ve ücretleriyle yönetimi
- Veteriner hekimlerin uzmanlık alanları, verebildiği hizmetler ve müsaitlik saatlerinin tanımlanması
- Hayvan sahiplerinin üye olup birden fazla evcil hayvan kaydedebilmesi; aşı kayıtları ve muayene notlarının tutulması
- Hekim müsaitliği ve hizmet süresine göre çakışma kontrollü randevu sistemi ve onay mekanizması (Bekliyor / Onaylandı / Reddedildi)
- LINQ sorgularıyla filtreleme yapan ve DTO döndüren REST API
- Yapay zekâ asistanlarının (Claude Desktop, VS Code vb.) çağırabileceği araçlar sunan **MCP (Model Context Protocol)** sunucusu

## Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10 LTS), C#, SQL Server, Entity Framework Core (Code First, Migration), LINQ, ASP.NET Core Identity, ModelContextProtocol.AspNetCore, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Roller

- **Admin** – klinik, hizmet ve hekim yönetimi, tüm randevuların onayı
- **Veteriner** – kendi randevularını onaylar/reddeder, muayene notu girer
- **Üye (Hayvan Sahibi)** – evcil hayvan ve aşı kayıtları, randevu alma

> Proje raporu geliştirme ilerledikçe bu dosyada tamamlanacaktır.
