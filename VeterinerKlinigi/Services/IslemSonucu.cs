namespace VeterinerKlinigi.Services
{
    // Servislerin "işlem başarılı mı, değilse neden?" sorusuna verdiği ortak cevap.
    // Böylece MVC, API ve MCP aynı hata mesajını kullanıcıya gösterebilir.
    public class IslemSonucu<T>
    {
        public bool Basarili { get; private init; }
        public string? Hata { get; private init; }
        public T? Veri { get; private init; }

        public static IslemSonucu<T> Basari(T veri) => new() { Basarili = true, Veri = veri };
        public static IslemSonucu<T> Basarisiz(string hata) => new() { Basarili = false, Hata = hata };
    }
}
