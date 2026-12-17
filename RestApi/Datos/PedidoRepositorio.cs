namespace RestApi.Datos;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RestApi.Entidades;

public class PedidoRepositorio(RestauranteContext db) : IPedidoRepositorio
{
    public async Task<List<PedidoRespuestaDto>> ListarAsync(DateOnly? fecha = null, int? usuarioId = null)
    {
        IQueryable<Pedido> query = db.Pedidos
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(p => p.Mesa)
            .Include(p => p.Usuario)
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Plato);

        if (fecha.HasValue)
        {
            var inicio = fecha.Value.ToDateTime(TimeOnly.MinValue);
            var fin = inicio.AddDays(1);
            query = query.Where(p => p.Fecha >= inicio && p.Fecha < fin);
        }

        if (usuarioId.HasValue)
        {
            query = query.Where(p => p.UsuarioId == usuarioId.Value);
        }

        var pedidos = await query
            .OrderByDescending(p => p.Fecha)
            .ToListAsync();

        return pedidos.Select(p => MapearADto(p)).ToList();
    }

    public async Task<PedidoRespuestaDto?> ObtenerPorIdAsync(int id)
    {
        var pedido = await db.Pedidos
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(p => p.Mesa)
            .Include(p => p.Usuario)
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Plato)
            .FirstOrDefaultAsync(p => p.Id == id);

        return pedido is null ? null : MapearADto(pedido);
    }

    public async Task<Pedido?> ObtenerEntidadPorIdAsync(int id)
    {
        return await db.Pedidos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<PedidoRespuestaDto> CrearAsync(
        int? mesaId,
        int? usuarioId,
        string tipoPedido,
        string? telefonoContacto,
        string? direccionEntrega,
        string? notas,
        List<(int PlatoId, int Cantidad)> items,
        bool esPedidoQr = false,
        string? tokenQr = null)
    {
        var platoIds = items.Select(i => i.PlatoId).Distinct().ToList();

        await using var transaccion = await db.Database.BeginTransactionAsync();

        if (esPedidoQr && (!mesaId.HasValue || string.IsNullOrWhiteSpace(tokenQr)))
            throw new ArgumentException("El código QR no es válido.");

        if (mesaId.HasValue)
        {
            var mesaActiva = await db.Mesas
                .FromSqlInterpolated(
                    $"SELECT * FROM Mesas WITH (UPDLOCK, HOLDLOCK) WHERE Id = {mesaId.Value} AND Activa = 1 AND ({tokenQr} IS NULL OR TokenQr = {tokenQr})")
                .AsNoTracking()
                .AnyAsync();

            if (!mesaActiva)
                throw new InvalidOperationException("La mesa está desactivada o ya no es válida.");
        }

        // Buscar precios reales actuales de los platos en la BD
        var platosDb = await db.Platos
            .AsNoTracking()
            .Where(p => platoIds.Contains(p.Id) && p.Disponible)
            .ToDictionaryAsync(p => p.Id);

        // Validar que todos los platos solicitados existan y estén disponibles
        foreach (var (platoId, _) in items)
        {
            if (!platosDb.ContainsKey(platoId))
            {
                throw new ArgumentException($"El plato {platoId} no existe o no se encuentra disponible.");
            }
        }

        // Descuento atómico de stock en orden determinístico por PlatoId para evitar condiciones de carrera y deadlocks
        foreach (var (platoId, cantidad) in items.OrderBy(i => i.PlatoId))
        {
            var filas = await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE Platos SET Stock = Stock - {cantidad} WHERE Id = {platoId} AND Disponible = 1 AND Stock >= {cantidad}");

            if (filas == 0)
            {
                var plato = platosDb[platoId];
                throw new InvalidOperationException(
                    $"Stock insuficiente para el plato '{plato.Nombre}'. Disponible: {plato.Stock ?? 0}, solicitado: {cantidad}."); // 409
            }
        }

        var pedido = new Pedido
        {
            MesaId = mesaId,
            UsuarioId = usuarioId,
            Fecha = DateTime.Now,
            Estado = EstadosPedido.Pendiente,
            TipoPedido = tipoPedido,
            EsPedidoQr = esPedidoQr,
            TelefonoContacto = telefonoContacto,
            DireccionEntrega = direccionEntrega,
            Notas = notas,
            Detalles = items.Select(i => new DetallesPedido
            {
                PlatoId = i.PlatoId,
                Cantidad = i.Cantidad,
                PrecioUnitario = platosDb[i.PlatoId].Precio
            }).ToList()
        };

        db.Pedidos.Add(pedido);
        await db.SaveChangesAsync();
        await transaccion.CommitAsync();

        // Cargar referencias opcionales para la respuesta
        if (mesaId.HasValue)
        {
            await db.Entry(pedido).Reference(p => p.Mesa).LoadAsync();
        }

        if (usuarioId.HasValue)
        {
            await db.Entry(pedido).Reference(p => p.Usuario).LoadAsync();
        }

        return MapearADto(pedido, platosDb);
    }

    public async Task<PedidoRespuestaDto?> ActualizarEstadoAsync(
        int id,
        string nuevoEstado,
        string estadoEsperado)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync();

        var pedido = await db.Pedidos
            .IgnoreQueryFilters()
            .Include(p => p.Mesa)
            .Include(p => p.Usuario)
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Plato)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido is null)
            return null;

        if (!string.Equals(pedido.Estado, estadoEsperado, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "El estado del pedido cambió mientras se procesaba la solicitud. Actualiza el pedido e inténtalo de nuevo.");
        }

        var filasActualizadas = await db.Pedidos
            .IgnoreQueryFilters()
            .Where(p => p.Id == id && p.Estado == estadoEsperado)
            .ExecuteUpdateAsync(actualizacion =>
                actualizacion.SetProperty(p => p.Estado, nuevoEstado));

        if (filasActualizadas != 1)
        {
            throw new InvalidOperationException(
                "El estado del pedido cambió mientras se procesaba la solicitud. Actualiza el pedido e inténtalo de nuevo.");
        }

        if (string.Equals(nuevoEstado, EstadosPedido.Cancelado, StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(estadoEsperado, EstadosPedido.Cancelado, StringComparison.OrdinalIgnoreCase))
        {
            foreach (var grupo in pedido.Detalles.GroupBy(d => d.PlatoId).OrderBy(g => g.Key))
            {
                var cantidadTotal = grupo.Sum(d => d.Cantidad);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE Platos SET Stock = Stock + {cantidadTotal} WHERE Id = {grupo.Key}");
            }
        }

        pedido.Estado = nuevoEstado;
        await transaccion.CommitAsync();

        return MapearADto(pedido);
    }

    private static PedidoRespuestaDto MapearADto(Pedido p, Dictionary<int, Plato>? platosCache = null)
    {
        var detallesDto = p.Detalles.Select(d =>
        {
            string nombrePlato = d.Plato?.Nombre
                ?? (platosCache != null && platosCache.TryGetValue(d.PlatoId, out var plato)
                    ? plato.Nombre
                    : $"Plato #{d.PlatoId}");

            decimal subtotal = Math.Round(d.Cantidad * d.PrecioUnitario, 2);

            return new DetallePedidoRespuestaDto(
                d.Id,
                d.PlatoId,
                nombrePlato,
                d.Cantidad,
                d.PrecioUnitario,
                subtotal
            );
        }).ToList();

        decimal total = detallesDto.Sum(d => d.Subtotal);

        return new PedidoRespuestaDto(
            p.Id,
            p.MesaId,
            p.Mesa?.Numero,
            p.UsuarioId,
            p.Fecha,
            p.Estado,
            total,
            detallesDto,
            p.TipoPedido,
            p.Usuario?.Nombre,
            p.TelefonoContacto,
            p.DireccionEntrega,
            p.Notas,
            p.EsPedidoQr,
            p.Mesa?.Numero
        );
    }
}
