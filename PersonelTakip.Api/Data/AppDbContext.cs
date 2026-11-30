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
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<Leave> Leaves => Set<Leave>();

    // Tablo kuralları: zorunlu alanlar, uzunluklar, benzersizlik, ilişkiler...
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

        modelBuilder.Entity<Attendance>(e =>
        {
            // Her kayıt bir personele ait; personel silinirse kayıtları da silinir
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
            // Bir personelin aynı gün için tek kaydı olabilir
            e.HasIndex(x => new { x.EmployeeId, x.WorkDate }).IsUnique();
        });

        modelBuilder.Entity<Leave>(e =>
        {
            e.HasOne(x => x.Employee).WithMany()
                .HasForeignKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);
            e.Property(x => x.Note).HasMaxLength(200);
        });
    }
}
