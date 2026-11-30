using Microsoft.EntityFrameworkCore;
using PersonelTakip.Api.Entities;

namespace PersonelTakip.Api.Data;

// DbContext: Uygulama ile veritabanı arasındaki köprü (EF Core).
// SQL yazmadan C# ile sorgu yapmamızı sağlar.
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // Her DbSet bir tabloyu temsil eder
    public DbSet<Employee> Employees => Set<Employee>();

    // Tablo kuralları: zorunlu alanlar, uzunluklar, benzersizlik...
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(e =>
        {
            e.Property(x => x.FirstName).IsRequired().HasMaxLength(50);
            e.Property(x => x.LastName).IsRequired().HasMaxLength(50);
            e.Property(x => x.Email).IsRequired().HasMaxLength(100);
            e.HasIndex(x => x.Email).IsUnique();          // aynı e-posta iki kez olamaz
            e.Property(x => x.MonthlySalary).HasPrecision(18, 2); // para: 2 ondalık
        });
    }
}
