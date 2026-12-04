namespace RestApi.Entidades;

using System;
using System.Collections.Generic;

// =============================================================================
// ESTADOS VÁLIDOS DE PEDIDO (Alineados estrictamente con ReporteRepositorio)
// =============================================================================
public static class EstadosPedido
{
    public const string Pendiente = "Pendiente";
    public const string Confirmado = "Confirmado";
    public const string EnPreparacion = "EnPreparacion";
    public const string Listo = "Listo";
    public const string Entregado = "Entregado";
    public const string Pagado = "Pagado";
    public const string Cancelado = "Cancelado";

    public static readonly string[] Todos =
        [Pendiente, Confirmado, EnPreparacion, Listo, Entregado, Pagado, Cancelado];
}

// =============================================================================
// DTOs PARA CREAR PEDIDO
// =============================================================================
public record ItemPedidoCrearDto(int PlatoId, int Cantidad);

public record CrearPedidoDto(int MesaId, List<ItemPedidoCrearDto> Items);

// =============================================================================
// DTO PARA ACTUALIZAR ESTADO DE PEDIDO
// =============================================================================
public record CambiarEstadoPedidoDto(string Estado);

// =============================================================================
// DTOs DE RESPUESTA DE PEDIDO
// =============================================================================
public record DetallePedidoRespuestaDto(
    int Id,
    int PlatoId,
    string Plato,
    int Cantidad,
    decimal PrecioUnitario,
    decimal Subtotal
);

public record PedidoRespuestaDto(
    int Id,
    int MesaId,
    int? MesaNumero,
    int? UsuarioId,
    DateTime Fecha,
    string Estado,
    decimal Total,
    List<DetallePedidoRespuestaDto> Detalles
);
