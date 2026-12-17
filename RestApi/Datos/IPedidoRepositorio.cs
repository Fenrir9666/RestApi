namespace RestApi.Datos;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RestApi.Entidades;

public interface IPedidoRepositorio
{
    // Listar pedidos (ordenados por fecha descendente, filtrables por fecha y/o usuario)
    Task<List<PedidoRespuestaDto>> ListarAsync(DateOnly? fecha = null, int? usuarioId = null);

    // Obtener un pedido específico por ID con sus detalles completos
    Task<PedidoRespuestaDto?> ObtenerPorIdAsync(int id);

    // Obtener la entidad básica para validaciones en la capa de negocio
    Task<Pedido?> ObtenerEntidadPorIdAsync(int id);

    // Crear un pedido calculando precios reales actuales en BD
    Task<PedidoRespuestaDto> CrearAsync(
        int? mesaId,
        int? usuarioId,
        string tipoPedido,
        string? telefonoContacto,
        string? direccionEntrega,
        string? notas,
        List<(int PlatoId, int Cantidad)> items,
        bool esPedidoQr = false,
        string? tokenQr = null);

    // Actualizar el estado de un pedido
    Task<PedidoRespuestaDto?> ActualizarEstadoAsync(
        int id,
        string nuevoEstado,
        string estadoEsperado);
}
