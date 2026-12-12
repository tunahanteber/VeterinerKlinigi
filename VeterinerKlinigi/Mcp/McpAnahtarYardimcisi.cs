using System.Security.Cryptography;
using System.Text;

namespace VeterinerKlinigi.Mcp
{
    public static class McpAnahtarYardimcisi
    {
        // Tahmin edilemez, 256 bitlik rastgele anahtar üretir. Örn: vk_3f9a...(64 hex karakter)
        public static string Uret() =>
            "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();

        // Veritabanında saklanacak SHA-256 özeti (64 hex karakter).
        public static string Ozetle(string anahtar) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));
    }
}
