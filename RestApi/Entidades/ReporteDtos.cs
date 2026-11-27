namespace RestApi.Entidades;

using System;
using System.Collections.Generic;

// DTO para representar un plato vendido agrupado con cantidad acumulada y total monetario
public record PlatoVendidoDto(string Plato, int Cantidad, decimal Total);

// DTO para representar el conteo de pedidos agrupados por estado
public record EstadoConteoDto(string Estado, int Cantidad);

// DTO consolidado para el reporte diario de ventas y métricas clave
public record ReporteDiaDto(
    DateOnly Fecha,
    int TotalPedidos,
    decimal TotalVendido,
    decimal TicketPromedio,
    List<PlatoVendidoDto> TopPlatos,
    List<EstadoConteoDto> PorEstado
);
