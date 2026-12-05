using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    // IdentityDbContext<ApplicationUser>: Identity tablolarını (AspNetUsers, AspNetRoles...)
    // kendi ApplicationUser sınıfımızla birlikte oluşturur.
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Her DbSet veritabanında bir tabloya karşılık gelir.
        public DbSet<Klinik> Klinikler => Set<Klinik>();
        public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
        public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
        public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
        public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
        public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
        public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
        public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
        public DbSet<Randevu> Randevular => Set<Randevu>();
        public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Identity tablolarının yapılandırması için bu satır ŞART, silinmemeli.
            base.OnModelCreating(builder);

            // ---- Para / kilo alanlarının hassasiyeti (SQL Server decimal(18,2)) ----
            builder.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(18, 2);
            builder.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(18, 2);
            builder.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(7, 2);

            // ---- Klinik ilişkileri ----
            // Restrict: içinde hizmet/veteriner varken klinik silinemez.
            // (SQL Server, aynı tabloya birden fazla "cascade" yolu olmasına izin vermez; bu yüzden Restrict.)
            builder.Entity<Hizmet>()
                .HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
                .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Veteriner>()
                .HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
                .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<KlinikCalismaSaati>()
                .HasOne(c => c.Klinik).WithMany(k => k.CalismaSaatleri)
                .HasForeignKey(c => c.KlinikId).OnDelete(DeleteBehavior.Cascade);

            // Aynı gün için iki çalışma saati satırı olmasın.
            builder.Entity<KlinikCalismaSaati>()
                .HasIndex(c => new { c.KlinikId, c.Gun }).IsUnique();

            // ---- Veteriner ilişkileri ----
            builder.Entity<Veteriner>()
                .HasOne(v => v.Kullanici).WithMany()
                .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.Restrict);

            // Bir kullanıcı hesabı en fazla bir veterinere bağlı olabilir.
            builder.Entity<Veteriner>()
                .HasIndex(v => v.KullaniciId).IsUnique()
                .HasFilter("[KullaniciId] IS NOT NULL");

            // Çoka-çok: Veteriner <-> Uzmanlik, Veteriner <-> Hizmet (ara tablo adlarını biz veriyoruz)
            builder.Entity<Veteriner>()
                .HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

            builder.Entity<Veteriner>()
                .HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
                .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

            builder.Entity<MusaitlikSaati>()
                .HasOne(m => m.Veteriner).WithMany(v => v.MusaitlikSaatleri)
                .HasForeignKey(m => m.VeterinerId).OnDelete(DeleteBehavior.Cascade);

            // ---- Evcil hayvan ilişkileri ----
            // Sahip silinirse hayvanları da silinir.
            builder.Entity<EvcilHayvan>()
                .HasOne(e => e.Sahip).WithMany(u => u.EvcilHayvanlar)
                .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);

            builder.Entity<AsiKaydi>()
                .HasOne(a => a.EvcilHayvan).WithMany(e => e.AsiKayitlari)
                .HasForeignKey(a => a.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

            // ---- Randevu ilişkileri ----
            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular)
                .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

            // Randevusu olan veteriner veya hizmet silinemez (geçmiş kayıtlar korunur).
            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
                .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet).WithMany(h => h.Randevular)
                .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);

            // Çakışma sorguları hızlı çalışsın diye index.
            builder.Entity<Randevu>()
                .HasIndex(r => new { r.VeterinerId, r.BaslangicZamani });

            // 1-1: Randevu <-> MuayeneNotu
            builder.Entity<MuayeneNotu>()
                .HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
                .HasForeignKey<MuayeneNotu>(m => m.RandevuId).OnDelete(DeleteBehavior.Cascade);

            // Başlangıç verileri (klinik, çalışma saatleri, hizmetler, uzmanlıklar)
            BaslangicVerileri.Ekle(builder);
        }
    }
}
