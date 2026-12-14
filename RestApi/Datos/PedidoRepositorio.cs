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
        List<(int PlatoId, int Cantidad)> items)
    {
        var platoIds = items.Select(i => i.PlatoId).Distinct().ToList();

        // Buscar precios reales actuales de los platos en la BD
        var platosDb = await db.Platos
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

        var pedido = new Pedido
        {
            MesaId = mesaId,
            UsuarioId = usuarioId,
            Fecha = DateTime.Now,
            Estado = EstadosPedido.Pendiente,
            TipoPedido = tipoPedido,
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

    public async Task<PedidoRespuestaDto?> ActualizarEstadoAsync(int id, string nuevoEstado)
    {
        var pedido = await db.Pedidos
            .IgnoreQueryFilters()
            .Include(p => p.Mesa)
            .Include(p => p.Usuario)
            .Include(p => p.Detalles)
                .ThenInclude(d => d.Plato)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido is null)
            return null;

        pedido.Estado = nuevoEstado;
        await db.SaveChangesAsync();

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
            p.Notas
        );
    }
}
