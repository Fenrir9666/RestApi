namespace RestApi.Datos;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RestApi.Entidades;

public interface IReporteRepositorio
{
    // Obtiene el número total de pedidos en la fecha indicada
    Task<int> ObtenerTotalPedidosAsync(DateOnly fecha);

    // Cantidad de pedidos agrupados por estado usando GROUP BY en base de datos
    Task<List<EstadoConteoDto>> ObtenerConteoPorEstadoAsync(DateOnly fecha);

    // Total vendido y ticket promedio de pedidos completados/cobrados ("Entregado", "Pagado")
    Task<(decimal TotalVendido, decimal TicketPromedio)> ObtenerVentasYTicketPromedioAsync(DateOnly fecha);

    // Top N platos más vendidos del día agrupando detalles por plato (orden descendente por cantidad)
    Task<List<PlatoVendidoDto>> ObtenerTopPlatosAsync(DateOnly fecha, int top = 5);
}
