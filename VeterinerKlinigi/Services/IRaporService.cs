using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Services
{
    public interface IRaporService
    {
        // Hizmet türüne göre randevu sayısı ve ciro. Tarih aralığı verilmezse tüm randevular.
        Task<List<HizmetRaporDto>> HizmetBazliRaporAsync(DateOnly? baslangic, DateOnly? bitis);
    }
}
