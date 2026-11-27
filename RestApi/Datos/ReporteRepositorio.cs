namespace RestApi.Datos;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using RestApi.Entidades;

public class ReporteRepositorio(RestauranteContext db) : IReporteRepositorio
{
    // =========================================================================
    // RANGO DEL DÍA: Desde 00:00:00 de fecha hasta antes de 00:00:00 del día siguiente
    // =========================================================================
    private static (DateTime Inicio, DateTime Fin) ObtenerRangoDia(DateOnly fecha)
    {
        var inicio = fecha.ToDateTime(TimeOnly.MinValue);
        var fin = inicio.AddDays(1);
        return (inicio, fin);
    }

    // =========================================================================
    // TOTAL PEDIDOS: Conteo general de pedidos del día en base de datos
    // =========================================================================
    public async Task<int> ObtenerTotalPedidosAsync(DateOnly fecha)
    {
        var (inicio, fin) = ObtenerRangoDia(fecha);

        return await db.Pedidos
            .AsNoTracking()
            .Where(p => p.Fecha >= inicio && p.Fecha < fin)
            .CountAsync();
    }

    // =========================================================================
    // CONTEO POR ESTADO: Agrupación en base de datos usando GROUP BY
    // =========================================================================
    public async Task<List<EstadoConteoDto>> ObtenerConteoPorEstadoAsync(DateOnly fecha)
    {
        var (inicio, fin) = ObtenerRangoDia(fecha);

        return await db.Pedidos
            .AsNoTracking()
            .Where(p => p.Fecha >= inicio && p.Fecha < fin)
            .GroupBy(p => p.Estado)
            .Select(g => new EstadoConteoDto(
                g.Key,
                g.Count()
            ))
            .ToListAsync();
    }

    // =========================================================================
    // TOTAL VENDIDO Y TICKET PROMEDIO: Pedidos cobrados ("Entregado" y "Pagado")
    // =========================================================================
    public async Task<(decimal TotalVendido, decimal TicketPromedio)> ObtenerVentasYTicketPromedioAsync(DateOnly fecha)
    {
        var (inicio, fin) = ObtenerRangoDia(fecha);

        // Filtramos en BD los pedidos completados o cobrados del día
        var pedidosCobrados = db.Pedidos
            .AsNoTracking()
            .Where(p => p.Fecha >= inicio && p.Fecha < fin &&
                       (p.Estado == "Entregado" || p.Estado == "Pagado"));

        var cantidadCobrados = await pedidosCobrados.CountAsync();

        // Resuelve sin errores cuando no haya pedidos (retorna 0 y 0m)
        if (cantidadCobrados == 0)
        {
            return (0m, 0m);
        }

        // Suma de detalles en SQL Server mediante SUM sin traer pedidos a memoria
        var totalVendido = await pedidosCobrados
            .SelectMany(p => p.Detalles)
            .SumAsync(d => (decimal?)(d.Cantidad * d.PrecioUnitario)) ?? 0m;

        // Ticket promedio = Total vendido dividido para la cantidad de pedidos cobrados
        var ticketPromedio = Math.Round(totalVendido / cantidadCobrados, 2);

        return (totalVendido, ticketPromedio);
    }

    // =========================================================================
    // TOP PLATOS: Agrupa detalles de pedidos del día por plato (Top 5)
    // =========================================================================
    public async Task<List<PlatoVendidoDto>> ObtenerTopPlatosAsync(DateOnly fecha, int top = 5)
    {
        var (inicio, fin) = ObtenerRangoDia(fecha);

        // Consulta LINQ traducida por EF Core a SQL con GROUP BY, SUM, ORDER BY DESC y TOP(5)
        // Ignoramos query filters en Platos para incluir ventas históricas de platos desactivados
        var consulta = from d in db.Detalles.AsNoTracking()
                       join p in db.Pedidos.AsNoTracking() on d.PedidoId equals p.Id
                       join plato in db.Platos.IgnoreQueryFilters() on d.PlatoId equals plato.Id
                       where p.Fecha >= inicio && p.Fecha < fin && p.Estado != "Cancelado"
                       group new { d.Cantidad, Total = d.Cantidad * d.PrecioUnitario } by plato.Nombre into g
                       orderby g.Sum(x => x.Cantidad) descending
                       select new PlatoVendidoDto(
                           g.Key,
                           g.Sum(x => x.Cantidad),
                           g.Sum(x => x.Total)
                       );

        return await consulta.Take(top).ToListAsync();
    }
}
