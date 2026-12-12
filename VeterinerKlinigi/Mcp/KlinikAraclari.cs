using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp
{
    // Yapay zekâ asistanının çağırabileceği MCP araçları.
    //  - [McpServerToolType]: bu sınıftaki araçları MCP sunucusu otomatik bulur.
    //  - [McpServerTool(Name = ...)]: asistanın gördüğü araç adı.
    //  - [Description]: asistan, aracı NE ZAMAN ve NASIL kullanacağını bu açıklamalardan anlar.
    //
    // ÖNEMLİ: Araçlar iş kurallarını kendileri yazmaz; MVC sayfaları ve REST API ile AYNI
    // servisleri (RandevuService, AsiService) çağırır. Her araç sadece giriş yapan üyenin verisini döndürür.
    [McpServerToolType]
    public class KlinikAraclari
    {
        private readonly ApplicationDbContext _db;
        private readonly IRandevuService _randevuServisi;
        private readonly IAsiService _asiServisi;
        private readonly IHttpContextAccessor _httpBaglami;

        public KlinikAraclari(ApplicationDbContext db, IRandevuService randevuServisi,
                              IAsiService asiServisi, IHttpContextAccessor httpBaglami)
        {
            _db = db;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _httpBaglami = httpBaglami;
        }

        // MCP anahtarından çözülen kullanıcının Id'si (McpAnahtarDogrulayici doldurur).
        private string? KullaniciId => _httpBaglami.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        private static object Hata(string mesaj) => new { basarili = false, hata = mesaj };

        // ------------------------------------------------------------------
        [McpServerTool(Name = "hizmetleri_listele")]
        [Description("Klinikte sunulan aktif hizmetleri (id, ad, süre, ücret) listeler. " +
                     "uygun_saatler ve randevu_olustur araçlarında gereken hizmetId buradan alınır.")]
        public async Task<object> HizmetleriListele()
        {
            return await _db.Hizmetler.AsNoTracking()
                .Where(h => h.AktifMi)
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id, Ad = h.Ad, Aciklama = h.Aciklama, SureDakika = h.SureDakika,
                    Ucret = h.Ucret, AktifMi = h.AktifMi, VeterinerSayisi = h.Veterinerler.Count
                })
                .ToListAsync();
        }

        // ------------------------------------------------------------------
        [McpServerTool(Name = "evcil_hayvanlarim")]
        [Description("Kullanıcının kayıtlı evcil hayvanlarını (ad, tür, ırk, doğum tarihi, kilo) listeler.")]
        public async Task<object> EvcilHayvanlarim()
        {
            var kullaniciId = KullaniciId;
            if (kullaniciId == null) return Hata("Kimlik doğrulanamadı.");

            var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Where(e => e.SahipId == kullaniciId)
                .OrderBy(e => e.Ad)
                .ToListAsync();

            return hayvanlar.Select(EvcilHayvanDto.Olustur).ToList();
        }

        // ------------------------------------------------------------------
        // ÖDEVDEKİ ARAÇ 1: uygun_saatler(hizmetId, tarih)
        [McpServerTool(Name = "uygun_saatler")]
        [Description("Verilen hizmet ve tarih için o gün boş olan veteriner hekimleri ve boş saatlerini listeler. " +
                     "Hizmet süresi ve mevcut randevular hesaba katılır. Klinik kapalıysa nedeni 'bilgi' alanında yazar.")]
        public async Task<object> UygunSaatler(
            [Description("Hizmet numarası (hizmetleri_listele aracından alınır). Örn: 1 = Genel Muayene")] int hizmetId,
            [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-14")] string tarih)
        {
            if (!TarihCozumle(tarih, out var gun))
                return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır (örn: 2026-12-14).");

            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, gun); // AYNI servis
            return sonuc ?? Hata($"{hizmetId} numaralı aktif bir hizmet bulunamadı. hizmetleri_listele aracını kullanın.");
        }

        // ------------------------------------------------------------------
        // ÖDEVDEKİ ARAÇ 2: asi_takvimi(hayvanAdi)
        [McpServerTool(Name = "asi_takvimi")]
        [Description("Evcil hayvanın ADINA göre geçmiş aşılarını ve yaklaşan aşılarını (sonraki doz tarihi, kalan gün) döner. " +
                     "'siradakiAsi' alanı bir sonraki aşıyı gösterir. Örn: \"Pamuk'un bir sonraki aşısı ne zaman?\"")]
        public async Task<object> AsiTakvimi(
            [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
        {
            var kullaniciId = KullaniciId;
            if (kullaniciId == null) return Hata("Kimlik doğrulanamadı.");

            // Sadece bu kullanıcının hayvanları arasında arar (AYNI AsiService).
            var takvimler = await _asiServisi.AsiTakvimiAdIleGetirAsync(hayvanAdi, kullaniciId);
            if (takvimler.Count > 0)
                return takvimler;

            var adlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Where(e => e.SahipId == kullaniciId)
                .Select(e => e.Ad).ToListAsync();

            return Hata($"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı. " +
                        (adlar.Count > 0 ? $"Kayıtlı hayvanlarınız: {string.Join(", ", adlar)}." : "Kayıtlı hayvanınız yok."));
        }

        // ------------------------------------------------------------------
        // ÖDEVDEKİ ARAÇ 3 (veri yazan): randevu_olustur(...)
        [McpServerTool(Name = "randevu_olustur")]
        [Description("Evcil hayvan için 'Bekliyor' durumunda randevu talebi oluşturur (VERİ YAZAR). " +
                     "Saat uygun değilse (çakışma, mesai dışı, hekimin o hizmeti vermemesi vb.) randevu oluşturulmaz " +
                     "ve 'hata' alanında nedeni açıklanır. Önce uygun_saatler ile boş bir hekim/saat seçilmesi önerilir.")]
        public async Task<object> RandevuOlustur(
            [Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi,
            [Description("Hizmet numarası (hizmetleri_listele aracından)")] int hizmetId,
            [Description("Veteriner numarası (uygun_saatler sonucundaki veterinerId)")] int veterinerId,
            [Description("Tarih, yyyy-MM-dd. Örn: 2026-12-14")] string tarih,
            [Description("Saat, HH:mm. Örn: 10:30")] string saat,
            [Description("Hayvan sahibinin notu (isteğe bağlı)")] string? sahipNotu = null)
        {
            var kullaniciId = KullaniciId;
            if (kullaniciId == null) return Hata("Kimlik doğrulanamadı.");

            if (!TarihCozumle(tarih, out var gun))
                return Hata("Tarih yyyy-MM-dd biçiminde olmalıdır (örn: 2026-12-14).");
            if (!TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var saatDegeri))
                return Hata("Saat HH:mm biçiminde olmalıdır (örn: 10:30).");

            var ad = hayvanAdi.Trim();
            var hayvanlar = await _db.EvcilHayvanlar.AsNoTracking()
                .Where(e => e.SahipId == kullaniciId && e.Ad == ad)
                .ToListAsync();

            if (hayvanlar.Count == 0)
                return Hata($"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.");
            if (hayvanlar.Count > 1)
                return Hata($"'{hayvanAdi}' adında birden fazla hayvanınız var; lütfen web sitesinden randevu alın.");

            var istek = new RandevuOlusturIstegi
            {
                EvcilHayvanId = hayvanlar[0].Id,
                HizmetId = hizmetId,
                VeterinerId = veterinerId,
                Baslangic = gun.ToDateTime(saatDegeri),
                SahipNotu = sahipNotu
            };

            // Çakışma, müsaitlik, klinik saatleri... hepsi AYNI RandevuService'te kontrol edilir.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, kullaniciId);
            if (!sonuc.Basarili)
                return Hata(sonuc.Hata!);

            var randevu = await _db.Randevular.AsNoTracking()
                .Include(r => r.EvcilHayvan).Include(r => r.Hizmet)
                .Include(r => r.Veteriner).Include(r => r.MuayeneNotu)
                .FirstAsync(r => r.Id == sonuc.Veri!.Id);

            return new
            {
                basarili = true,
                mesaj = "Randevu talebi oluşturuldu. Durumu 'Bekliyor'; hekim veya yönetici onayladığında kesinleşecek.",
                randevu = RandevuDto.Olustur(randevu)
            };
        }

        private static bool TarihCozumle(string metin, out DateOnly tarih) =>
            DateOnly.TryParseExact(metin?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih);
    }
}
