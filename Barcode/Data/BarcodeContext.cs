using Barcode.Models;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Data
{
    public class BarcodeContext : DbContext
    {
        public BarcodeContext(DbContextOptions<BarcodeContext> options) : base(options) { }

        public DbSet<Usuario> Usuarios => Set<Usuario>();
        public DbSet<Producto> Productos => Set<Producto>();
        public DbSet<Ingreso> Ingresos => Set<Ingreso>();
        public DbSet<Egreso> Egresos => Set<Egreso>();
        public DbSet<Posicion> Posiciones => Set<Posicion>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Los nombres de tabla se declaran de forma explícita: MySQL distingue
            // mayúsculas y minúsculas en los nombres de tabla sobre Linux, y el esquema
            // existente los usa en minúscula.
            modelBuilder.Entity<Usuario>(e =>
            {
                e.ToTable("usuarios");
                e.HasKey(u => u.Id);
                e.Property(u => u.Categoria).HasColumnName("categoria").HasMaxLength(50);
                e.Property(u => u.PasswordHash).HasMaxLength(255);
                e.HasIndex(u => u.Correo).IsUnique();
                e.Ignore(u => u.EsAdministrador);
            });

            modelBuilder.Entity<Producto>(e =>
            {
                e.ToTable("productos");
                e.HasKey(p => p.Id);
                e.Property(p => p.Nombre).HasColumnName("nombre");
                e.Property(p => p.Descripcion).HasColumnName("descripcion");
                e.Property(p => p.Precio).HasColumnName("precio").HasPrecision(10, 2);
                e.HasIndex(p => p.CodigoProducto).IsUnique();
            });

            modelBuilder.Entity<Ingreso>(e =>
            {
                e.ToTable("ingresos");
                e.HasKey(i => i.Id);
                e.Property(i => i.Cantidad).HasColumnName("cantidad");
                e.Property(i => i.Precio).HasPrecision(10, 2);
                e.HasOne(i => i.Usuario)
                    .WithMany()
                    .HasForeignKey(i => i.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(i => i.CodigoProducto);
                e.HasIndex(i => i.FechaHora);
            });

            modelBuilder.Entity<Egreso>(e =>
            {
                e.ToTable("egresos");
                e.HasKey(g => g.Id);
                e.Property(g => g.Cantidad).HasColumnName("cantidad");
                e.Property(g => g.PrecioUnitario).HasPrecision(10, 2);
                e.Ignore(g => g.Total);
                e.HasOne(g => g.Usuario)
                    .WithMany()
                    .HasForeignKey(g => g.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasOne(g => g.Producto)
                    .WithMany()
                    .HasForeignKey(g => g.ProductoId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(g => g.FechaHora);
            });

            modelBuilder.Entity<Posicion>(e =>
            {
                e.ToTable("posiciones");
                e.HasKey(p => p.Id);
                // El esquema usa snake_case en estas dos columnas.
                e.Property(p => p.RendijaOrigen).HasColumnName("rendija_origen").HasMaxLength(50);
                e.Property(p => p.RendijaDestino).HasColumnName("rendija_destino").HasMaxLength(50);
                e.HasOne(p => p.Usuario)
                    .WithMany()
                    .HasForeignKey(p => p.UsuarioId)
                    .OnDelete(DeleteBehavior.Restrict);
                e.HasIndex(p => p.CodigoProducto);
            });
        }
    }
}
