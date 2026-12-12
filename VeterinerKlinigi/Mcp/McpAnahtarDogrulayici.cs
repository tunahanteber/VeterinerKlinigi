using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Mcp
{
    // MCP isteklerindeki "Authorization: Bearer vk_..." başlığını doğrulayan kimlik doğrulama şeması.
    // Anahtar geçerliyse, isteği o kullanıcı (ve rolleri) adına yapılmış sayar.
    public class McpAnahtarDogrulayici : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SemaAdi = "McpAnahtari";
        public const string PolitikaAdi = "McpErisimi";

        private readonly ApplicationDbContext _db;
        private readonly IUserClaimsPrincipalFactory<ApplicationUser> _kimlikFabrikasi;

        public McpAnahtarDogrulayici(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
                                     UrlEncoder encoder, ApplicationDbContext db,
                                     IUserClaimsPrincipalFactory<ApplicationUser> kimlikFabrikasi)
            : base(options, logger, encoder)
        {
            _db = db;
            _kimlikFabrikasi = kimlikFabrikasi;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var baslik = Request.Headers.Authorization.ToString();
            if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return AuthenticateResult.NoResult(); // başlık yok -> 401

            var anahtar = baslik["Bearer ".Length..].Trim();
            if (string.IsNullOrEmpty(anahtar))
                return AuthenticateResult.Fail("Erişim anahtarı boş.");

            // Gelen anahtarın özetini alıp veritabanındaki özetle karşılaştırıyoruz.
            var ozet = McpAnahtarYardimcisi.Ozetle(anahtar);
            var kullanici = await _db.Users.FirstOrDefaultAsync(u => u.McpAnahtarOzeti == ozet);
            if (kullanici == null)
                return AuthenticateResult.Fail("Geçersiz erişim anahtarı.");

            // Kullanıcının Id, e-posta ve ROL bilgilerini içeren kimliği oluştur.
            var principal = await _kimlikFabrikasi.CreateAsync(kullanici);
            var kimlik = new ClaimsIdentity(principal.Claims, SemaAdi);

            return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(kimlik), SemaAdi));
        }
    }
}
