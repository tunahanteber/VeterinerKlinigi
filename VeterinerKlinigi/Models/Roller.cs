namespace VeterinerKlinigi.Models
{
    // Rol adlarını tek bir yerde tutuyoruz; böylece kodun her yerinde "Admin" diye
    // elle yazıp yazım hatası yapma riski olmaz. Kullanım: [Authorize(Roles = Roller.Admin)]
    public static class Roller
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";

        public static readonly string[] Tumu = { Admin, Veteriner, Uye };
    }
}
