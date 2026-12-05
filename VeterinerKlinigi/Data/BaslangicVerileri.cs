using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    // HasData ile verilen kayıtlar migration'a eklenir ve veritabanı oluşturulurken otomatik yazılır.
    public static class BaslangicVerileri
    {
        public static void Ekle(ModelBuilder builder)
        {
            builder.Entity<Klinik>().HasData(new Klinik
            {
                Id = 1,
                Ad = "Pati Dostu Veteriner Kliniği",
                Adres = "Esentepe Mah. Üniversite Cad. No:1, Serdivan / Sakarya",
                Telefon = "02642950000",
                Eposta = "iletisim@patidostu.com"
            });

            // Hafta içi 09:00-18:00, Cumartesi 10:00-16:00, Pazar kapalı.
            builder.Entity<KlinikCalismaSaati>().HasData(
                new KlinikCalismaSaati { Id = 1, KlinikId = 1, Gun = DayOfWeek.Monday,    AcilisSaati = new TimeOnly(9, 0),  KapanisSaati = new TimeOnly(18, 0) },
                new KlinikCalismaSaati { Id = 2, KlinikId = 1, Gun = DayOfWeek.Tuesday,   AcilisSaati = new TimeOnly(9, 0),  KapanisSaati = new TimeOnly(18, 0) },
                new KlinikCalismaSaati { Id = 3, KlinikId = 1, Gun = DayOfWeek.Wednesday, AcilisSaati = new TimeOnly(9, 0),  KapanisSaati = new TimeOnly(18, 0) },
                new KlinikCalismaSaati { Id = 4, KlinikId = 1, Gun = DayOfWeek.Thursday,  AcilisSaati = new TimeOnly(9, 0),  KapanisSaati = new TimeOnly(18, 0) },
                new KlinikCalismaSaati { Id = 5, KlinikId = 1, Gun = DayOfWeek.Friday,    AcilisSaati = new TimeOnly(9, 0),  KapanisSaati = new TimeOnly(18, 0) },
                new KlinikCalismaSaati { Id = 6, KlinikId = 1, Gun = DayOfWeek.Saturday,  AcilisSaati = new TimeOnly(10, 0), KapanisSaati = new TimeOnly(16, 0) },
                new KlinikCalismaSaati { Id = 7, KlinikId = 1, Gun = DayOfWeek.Sunday,    AcilisSaati = new TimeOnly(0, 0),  KapanisSaati = new TimeOnly(0, 0), KapaliMi = true }
            );

            builder.Entity<Hizmet>().HasData(
                new Hizmet { Id = 1, KlinikId = 1, Ad = "Genel Muayene",   SureDakika = 30, Ucret = 750m,  Aciklama = "Genel sağlık kontrolü ve fiziksel muayene." },
                new Hizmet { Id = 2, KlinikId = 1, Ad = "Aşı Uygulaması",  SureDakika = 15, Ucret = 500m,  Aciklama = "Karma, kuduz, iç-dış parazit vb. aşı uygulamaları." },
                new Hizmet { Id = 3, KlinikId = 1, Ad = "Kısırlaştırma",   SureDakika = 90, Ucret = 4500m, Aciklama = "Genel anestezi altında kısırlaştırma operasyonu." },
                new Hizmet { Id = 4, KlinikId = 1, Ad = "Diş Temizliği",   SureDakika = 60, Ucret = 2000m, Aciklama = "Diş taşı temizliği ve ağız bakımı." },
                new Hizmet { Id = 5, KlinikId = 1, Ad = "Tıraş ve Bakım",  SureDakika = 60, Ucret = 1000m, Aciklama = "Tüy kesimi, yıkama, tırnak kesimi." }
            );

            builder.Entity<Uzmanlik>().HasData(
                new Uzmanlik { Id = 1, Ad = "Küçük Hayvan Hekimliği" },
                new Uzmanlik { Id = 2, Ad = "Egzotik Hayvan Hekimliği" },
                new Uzmanlik { Id = 3, Ad = "Cerrahi" },
                new Uzmanlik { Id = 4, Ad = "Dermatoloji" },
                new Uzmanlik { Id = 5, Ad = "İç Hastalıkları" }
            );
        }
    }
}
