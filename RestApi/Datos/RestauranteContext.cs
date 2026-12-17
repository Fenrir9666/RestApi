// Datos/RestauranteContext.cs
using Microsoft.EntityFrameworkCore;
using RestApi.Entidades;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace RestApi.Datos;

public class RestauranteContext(
    DbContextOptions<RestauranteContext> options)
    : DbContext(options)
{
    public DbSet<Plato> Platos => Set<Plato>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Mesa> Mesas => Set<Mesa>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<DetallesPedido> Detalles => Set<DetallesPedido>();

    protected override void OnModelCreating(ModelBuilder mb)
    {
        mb.Entity<Mesa>(e =>
        {
            e.Property(m => m.TokenQr)
                .HasMaxLength(64)
                .HasDefaultValueSql("LOWER(REPLACE(CONVERT(nvarchar(36), NEWID()), N'-', N''))")
                .IsRequired();
            e.Property(m => m.Activa).HasDefaultValue(true);
            e.HasIndex(m => m.TokenQr).IsUnique().HasDatabaseName("IX_Mesas_TokenQr");
        });

        mb.Entity<Plato>(e =>
        {
            e.Property(p => p.Precio).HasPrecision(10, 2);
            e.Property(p => p.Descripcion).IsRequired(false);
            e.Property(p => p.ImagenUrl).HasMaxLength(500).IsRequired(false);
            e.Property(p => p.Stock).HasDefaultValue(50);
            e.Ignore(p => p.Categoria);   // viene del JOIN
            e.HasQueryFilter(p => p.Disponible);
        });

        mb.Entity<DetallesPedido>(e =>
        {
            e.ToTable("DetallesPedido");   // nombre real
            e.Property(d => d.PrecioUnitario)
             .HasPrecision(10, 2);

            e.HasOne(d => d.Plato)
             .WithMany()
             .HasForeignKey(d => d.PlatoId);
        });

        mb.Entity<Usuario>(e =>
        {
            e.Property(u => u.Telefono).HasMaxLength(25).IsRequired(false);
            e.Property(u => u.Direccion).HasMaxLength(250).IsRequired(false);
        });

        mb.Entity<Pedido>(e =>
        {
            e.Property(p => p.TipoPedido)
             .HasMaxLength(20)
             .HasDefaultValue(TiposPedido.Local);
            e.Property(p => p.TelefonoContacto).HasMaxLength(25).IsRequired(false);
            e.Property(p => p.DireccionEntrega).HasMaxLength(250).IsRequired(false);
            e.Property(p => p.Notas).HasMaxLength(300).IsRequired(false);
            e.Property(p => p.EsPedidoQr).HasDefaultValue(false);

            e.HasMany(p => p.Detalles)
             .WithOne()
             .HasForeignKey(d => d.PedidoId);

            e.HasOne(p => p.Mesa)
             .WithMany()
             .IsRequired(false);

            e.HasOne(p => p.Usuario)
             .WithMany()
             .HasForeignKey(p => p.UsuarioId)
             .IsRequired(false);
        });
    }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Muestra solo los comandos SQL ejecutados en consola
        optionsBuilder.LogTo(
            Console.WriteLine,
            new[] { DbLoggerCategory.Database.Command.Name },
            LogLevel.Information
        );
    }
}
