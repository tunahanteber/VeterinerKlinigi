using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Services
{
    public interface IAsiService
    {
        // Bir evcil hayvanın aşı takvimi. sahipId verilirse sadece o üyenin hayvanına bakılır
        // (üye için zorunlu); null verilirse (Admin/Veteriner) sahip filtresi uygulanmaz.
        Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string? sahipId);

        // Hayvanın ADINA göre arama (MCP'deki asi_takvimi aracı için). Sadece o üyenin hayvanları aranır.
        Task<List<AsiTakvimiDto>> AsiTakvimiAdIleGetirAsync(string hayvanAdi, string sahipId);
    }
}
