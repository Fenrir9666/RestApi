namespace RestApi.Negocio;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RestApi.Datos;
using RestApi.Entidades;

public class ReporteServicio(IReporteRepositorio repo)
{
    // =========================================================================
    // REPORTE DEL DÍA: Coordina la obtención de métricas y arma el DTO final
    // =========================================================================
    public async Task<ReporteDiaDto> ObtenerReporteDiaAsync(DateOnly fecha)
    {
        // 1. Verificamos el total de pedidos registrados en el día
        var totalPedidos = await repo.ObtenerTotalPedidosAsync(fecha);

        // 2. Si el día no tiene pedidos, devuelve 200 OK con ceros y listas vacías (nunca error)
        if (totalPedidos == 0)
        {
            return new ReporteDiaDto(
                Fecha: fecha,
                TotalPedidos: 0,
                TotalVendido: 0m,
                TicketPromedio: 0m,
                TopPlatos: [],
                PorEstado: []
            );
        }

        // 3. Consultamos las métricas agregadas directamente calculadas en SQL Server
        var porEstado = await repo.ObtenerConteoPorEstadoAsync(fecha);
        var (totalVendido, ticketPromedio) = await repo.ObtenerVentasYTicketPromedioAsync(fecha);
        var topPlatos = await repo.ObtenerTopPlatosAsync(fecha, 5);

        // 4. Construimos y retornamos el ReporteDiaDto consolidado
        return new ReporteDiaDto(
            Fecha: fecha,
            TotalPedidos: totalPedidos,
            TotalVendido: totalVendido,
            TicketPromedio: ticketPromedio,
            TopPlatos: topPlatos,
            PorEstado: porEstado
        );
    }
}
