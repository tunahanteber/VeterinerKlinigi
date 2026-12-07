using VeterinerKlinigi.Dtos;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    // Interface (arayüz): servisin NE yaptığını tanımlar, NASIL yaptığını değil.
    // Controller'lar, API ve MCP bu arayüze bağlıdır; gerçek sınıf Program.cs'te eşleştirilir.
    public interface IRandevuService
    {
        // Seçilen hizmet ve tarih için boş olan hekim ve saatleri listeler.
        // veterinerId verilirse sadece o hekime bakar. Hizmet yoksa null döner.
        Task<UygunSaatlerSonucDto?> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih, int? veterinerId = null);

        // Randevu alınabilir mi? Alınamıyorsa nedenini (Türkçe) döndürür, alınabiliyorsa null.
        Task<string?> UygunlukKontrolEtAsync(int veterinerId, int hizmetId, int evcilHayvanId,
                                              DateTime baslangic, int? haricTutulacakRandevuId = null);

        // "Bekliyor" durumunda randevu oluşturur. sahipId: işlemi yapan üyenin Id'si.
        Task<IslemSonucu<Randevu>> RandevuOlusturAsync(RandevuOlusturIstegi istek, string sahipId);

        // Admin veya randevunun ait olduğu veteriner tarafından yapılabilen işlemler.
        Task<IslemSonucu<Randevu>> OnaylaAsync(int randevuId, string kullaniciId, bool adminMi);
        Task<IslemSonucu<Randevu>> ReddetAsync(int randevuId, string kullaniciId, bool adminMi, string? redNedeni);
        Task<IslemSonucu<Randevu>> TamamlaAsync(int randevuId, string kullaniciId, bool adminMi);
        Task<IslemSonucu<MuayeneNotu>> MuayeneNotuKaydetAsync(int randevuId, string kullaniciId, bool adminMi,
                                                              string teshis, string? tedavi, string? oneriler);

        // Hayvan sahibinin kendi randevusunu iptal etmesi.
        Task<IslemSonucu<Randevu>> IptalEtAsync(int randevuId, string sahipId);
    }
}
