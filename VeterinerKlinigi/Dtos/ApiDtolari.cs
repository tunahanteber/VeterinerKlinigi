using VeterinerKlinigi.Models;
using VeterinerKlinigi.Yardimcilar;

namespace VeterinerKlinigi.Dtos
{
    // REST API'nin döndürdüğü DTO'lar.
    // Neden entity değil de DTO?
    //  - Gereksiz/gizli alanlar dışarı çıkmaz (ör. SahipId, KullaniciId, şifre özetleri).
    //  - Döngüsel ilişkiler (Veteriner -> Randevu -> Veteriner ...) JSON'da sonsuz döngü yaratmaz.
    //  - Veritabanı yapısı değişse bile API'nin sözleşmesi sabit kalır.

    public class VeterinerDto
    {
        public int Id { get; set; }
        public string? Unvan { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Soyad { get; set; } = string.Empty;
        public string AdSoyad => $"{Unvan} {Ad} {Soyad}".Trim();
        public List<string> Uzmanliklar { get; set; } = new();
        public List<string> Hizmetler { get; set; } = new();
    }

    public class VeterinerDetayDto : VeterinerDto
    {
        public string? Telefon { get; set; }
        public string? Biyografi { get; set; }
        public List<MusaitlikDto> Musaitlikler { get; set; } = new();
    }

    public class MusaitlikDto
    {
        public string Gun { get; set; } = string.Empty;
        public TimeOnly Baslangic { get; set; }
        public TimeOnly Bitis { get; set; }
    }

    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string? Aciklama { get; set; }
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public bool AktifMi { get; set; }
        public int VeterinerSayisi { get; set; }
    }

    public class EvcilHayvanDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string? Irk { get; set; }
        public DateOnly DogumTarihi { get; set; }
        public decimal Kilo { get; set; }

        public static EvcilHayvanDto Olustur(EvcilHayvan e) => new()
        {
            Id = e.Id,
            Ad = e.Ad,
            Tur = e.Tur.GorunenAd(),
            Irk = e.Irk,
            DogumTarihi = e.DogumTarihi,
            Kilo = e.Kilo
        };
    }

    public class RandevuDto
    {
        public int Id { get; set; }
        public DateTime BaslangicZamani { get; set; }
        public DateTime BitisZamani { get; set; }
        public string Durum { get; set; } = string.Empty;
        public int EvcilHayvanId { get; set; }
        public string EvcilHayvanAdi { get; set; } = string.Empty;
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public string VeterinerAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string? SahipNotu { get; set; }
        public string? RedNedeni { get; set; }
        public bool MuayeneNotuVarMi { get; set; }

        // Include edilmiş bir Randevu entity'sinden DTO üretir.
        public static RandevuDto Olustur(Randevu r) => new()
        {
            Id = r.Id,
            BaslangicZamani = r.BaslangicZamani,
            BitisZamani = r.BitisZamani,
            Durum = r.Durum.GorunenAd(),
            EvcilHayvanId = r.EvcilHayvanId,
            EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? string.Empty,
            HizmetId = r.HizmetId,
            HizmetAdi = r.Hizmet?.Ad ?? string.Empty,
            VeterinerId = r.VeterinerId,
            VeterinerAdi = r.Veteriner?.AdSoyad ?? string.Empty,
            SureDakika = r.SureDakika,
            Ucret = r.Ucret,
            SahipNotu = r.SahipNotu,
            RedNedeni = r.RedNedeni,
            MuayeneNotuVarMi = r.MuayeneNotu != null
        };
    }

    // Hizmet türüne göre randevu sayısı ve ciro raporunun tamamı
    public class HizmetCiroRaporuDto
    {
        public DateOnly? Baslangic { get; set; }
        public DateOnly? Bitis { get; set; }
        public int ToplamRandevu { get; set; }
        public decimal ToplamCiro { get; set; }
        public List<HizmetRaporDto> Hizmetler { get; set; } = new();
    }
}
