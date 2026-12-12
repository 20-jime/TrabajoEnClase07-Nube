using Microsoft.EntityFrameworkCore;
using Parqueo.Repositorio.Modelos;

namespace Parqueo.Repositorio.Contexto;

public class ParqueoDbContext : DbContext
{
    public ParqueoDbContext(DbContextOptions<ParqueoDbContext> options) : base(options) { }

    public DbSet<PrqAutomovil> Automoviles => Set<PrqAutomovil>();
    public DbSet<PrqParqueo> Parqueos => Set<PrqParqueo>();
    public DbSet<PrqIngresoAutomovil> IngresoAutomoviles => Set<PrqIngresoAutomovil>();

    // Seguridad
    public DbSet<PrqUsuario> Usuarios => Set<PrqUsuario>();
    public DbSet<PrqRol> Roles => Set<PrqRol>();
    public DbSet<PrqUsuarioRol> UsuarioRoles => Set<PrqUsuarioRol>();
    public DbSet<PrqRolPermiso> RolPermisos => Set<PrqRolPermiso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PrqAutomovil>(e =>
        {
            e.ToTable("PRQ_Automoviles");
            e.HasKey(a => a.Id);
            e.Property(a => a.Color).HasMaxLength(30).IsRequired();
            e.Property(a => a.Fabricante).HasMaxLength(50).IsRequired();
            e.Property(a => a.Tipo).HasMaxLength(20).IsRequired();
        });

        modelBuilder.Entity<PrqParqueo>(e =>
        {
            e.ToTable("PRQ_Parqueos");
            e.HasKey(p => p.Id);
            e.Property(p => p.NombreProvincia).HasMaxLength(50).IsRequired();
            e.Property(p => p.Nombre).HasMaxLength(100).IsRequired();
            e.Property(p => p.PrecioPorHora).HasConversion<double>();
        });

        modelBuilder.Entity<PrqIngresoAutomovil>(e =>
        {
            e.ToTable("PRQ_IngresoAutomoviles");
            e.HasKey(i => i.Consecutivo);
            e.Property(i => i.Consecutivo).ValueGeneratedOnAdd();
            e.HasOne(i => i.Parqueo).WithMany().HasForeignKey(i => i.IdParqueo);
            e.HasOne(i => i.Automovil).WithMany().HasForeignKey(i => i.IdAutomovil);
        });

        // ---------------- Seguridad ----------------
        modelBuilder.Entity<PrqUsuario>(e =>
        {
            e.ToTable("PRQ_Usuarios");
            e.HasKey(u => u.Id);
            e.Property(u => u.Proveedor).HasMaxLength(30).IsRequired();
            e.Property(u => u.IdExterno).HasMaxLength(100).IsRequired();
            e.Property(u => u.NombreUsuario).HasMaxLength(100).IsRequired();
            e.Property(u => u.Nombre).HasMaxLength(150).IsRequired();
            e.Property(u => u.Correo).HasMaxLength(150);
            e.HasIndex(u => new { u.Proveedor, u.IdExterno }).IsUnique();
        });

        modelBuilder.Entity<PrqRol>(e =>
        {
            e.ToTable("PRQ_Roles");
            e.HasKey(r => r.Id);
            e.Property(r => r.Nombre).HasMaxLength(50).IsRequired();
            e.Property(r => r.Descripcion).HasMaxLength(200);
            e.HasIndex(r => r.Nombre).IsUnique();
        });

        modelBuilder.Entity<PrqUsuarioRol>(e =>
        {
            e.ToTable("PRQ_UsuarioRoles");
            e.HasKey(ur => new { ur.IdUsuario, ur.IdRol });
            e.HasOne<PrqUsuario>().WithMany().HasForeignKey(ur => ur.IdUsuario);
            e.HasOne<PrqRol>().WithMany().HasForeignKey(ur => ur.IdRol);
        });

        modelBuilder.Entity<PrqRolPermiso>(e =>
        {
            e.ToTable("PRQ_RolPermisos");
            e.HasKey(p => p.Id);
            e.Property(p => p.Controlador).HasMaxLength(50).IsRequired();
            e.Property(p => p.NivelAcceso).HasMaxLength(20).IsRequired();
            e.HasOne<PrqRol>().WithMany().HasForeignKey(p => p.IdRol);
            e.HasIndex(p => new { p.IdRol, p.Controlador }).IsUnique();
        });
    }
}
