namespace RestApi.Negocio;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RestApi.Datos;
using RestApi.Entidades;

public class PedidoServicio(IPedidoRepositorio repo, IMesaRepositorio mesaRepo)
{
    // =========================================================================
    // LISTAR: Obtiene la lista de pedidos con detalles completos y nombres
    // =========================================================================
    public Task<List<PedidoRespuestaDto>> ListarAsync(DateOnly? fecha = null) =>
        repo.ListarAsync(fecha);

    // =========================================================================
    // OBTENER POR ID: Obtiene un pedido específico con sus detalles
    // =========================================================================
    public async Task<PedidoRespuestaDto> ObtenerPorIdAsync(int id)
    {
        var pedido = await repo.ObtenerPorIdAsync(id);
        if (pedido is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        return pedido;
    }

    // =========================================================================
    // CREAR: Aplica reglas de negocio y delega la creación con precios de BD
    // =========================================================================
    public async Task<PedidoRespuestaDto> CrearPedidoAsync(CrearPedidoDto dto, int? usuarioId)
    {
        if (dto is null)
            throw new ArgumentException("Los datos del pedido son obligatorios."); // 400

        if (dto.MesaId <= 0)
            throw new ArgumentException("Debe especificar una mesa válida."); // 400

        // 1. Validar que la mesa exista en la base de datos
        var mesa = await mesaRepo.ObtenerPorIdAsync(dto.MesaId);
        if (mesa is null)
            throw new KeyNotFoundException($"No existe la mesa {dto.MesaId}."); // 404

        // 2. Validar que la lista de ítems no esté vacía
        if (dto.Items is null || dto.Items.Count == 0)
            throw new ArgumentException("El pedido debe contener al menos un plato."); // 400

        // 3. Validar cada ítem (platoId válido y cantidades > 0)
        foreach (var item in dto.Items)
        {
            if (item.PlatoId <= 0)
                throw new ArgumentException("El identificador del plato debe ser mayor a 0."); // 400

            if (item.Cantidad <= 0)
                throw new ArgumentException($"La cantidad para el plato {item.PlatoId} debe ser mayor a 0."); // 400
        }

        var itemsTupla = dto.Items.Select(i => (i.PlatoId, i.Cantidad)).ToList();
        return await repo.CrearAsync(dto.MesaId, usuarioId, itemsTupla);
    }

    // =========================================================================
    // CAMBIAR ESTADO: Valida transiciones y reglas de ciclo de vida del pedido
    // =========================================================================
    public async Task<PedidoRespuestaDto> CambiarEstadoAsync(int id, string? nuevoEstado)
    {
        if (string.IsNullOrWhiteSpace(nuevoEstado))
            throw new ArgumentException("El nuevo estado es obligatorio."); // 400

        var estadoNormalizado = nuevoEstado.Trim();

        // 1. Validar que el estado pertenezca a la lista de estados válidos
        var estadoCoincidente = EstadosPedido.Todos.FirstOrDefault(e =>
            string.Equals(e, estadoNormalizado, StringComparison.OrdinalIgnoreCase));

        if (estadoCoincidente is null)
        {
            throw new ArgumentException(
                $"Estado '{nuevoEstado}' inválido. Estados permitidos: {string.Join(", ", EstadosPedido.Todos)}."); // 400
        }

        // 2. Validar que el pedido exista
        var pedidoActual = await repo.ObtenerEntidadPorIdAsync(id);
        if (pedidoActual is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        // 3. Si el pedido ya está Pagado o Cancelado, no se puede alterar más
        if (pedidoActual.Estado == EstadosPedido.Pagado || pedidoActual.Estado == EstadosPedido.Cancelado)
        {
            throw new InvalidOperationException(
                $"No se puede cambiar el estado de un pedido que ya está '{pedidoActual.Estado}'."); // 409
        }

        // 4. Si se intenta cambiar al mismo estado actual
        if (string.Equals(pedidoActual.Estado, estadoCoincidente, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"El pedido ya se encuentra en estado '{pedidoActual.Estado}'."); // 409
        }

        // 5. Validar flujo de transiciones permitidas
        ValidarTransicion(pedidoActual.Estado, estadoCoincidente);

        var actualizado = await repo.ActualizarEstadoAsync(id, estadoCoincidente);
        if (actualizado is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        return actualizado;
    }

    private static void ValidarTransicion(string estadoActual, string nuevoEstado)
    {
        var transiciones = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [EstadosPedido.Pendiente] = [EstadosPedido.EnPreparacion, EstadosPedido.Cancelado],
            [EstadosPedido.EnPreparacion] = [EstadosPedido.Listo, EstadosPedido.Cancelado],
            [EstadosPedido.Listo] = [EstadosPedido.Entregado, EstadosPedido.Cancelado],
            [EstadosPedido.Entregado] = [EstadosPedido.Pagado]
        };

        if (transiciones.TryGetValue(estadoActual, out var estadosPermitidos))
        {
            if (!estadosPermitidos.Contains(nuevoEstado, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"No se permite cambiar el estado de '{estadoActual}' a '{nuevoEstado}'. Transiciones válidas: {string.Join(", ", estadosPermitidos)}."); // 409
            }
        }
    }
}
