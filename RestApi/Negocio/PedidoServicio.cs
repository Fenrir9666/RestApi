namespace RestApi.Negocio;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RestApi.Datos;
using RestApi.Entidades;

public class PedidoServicio(
    IPedidoRepositorio repo,
    IMesaRepositorio mesaRepo,
    IUsuarioRepositorio usuarioRepo)
{
    // =========================================================================
    // LISTAR: Obtiene pedidos (todos para personal, o filtrados por usuario)
    // =========================================================================
    public Task<List<PedidoRespuestaDto>> ListarAsync(DateOnly? fecha = null, int? usuarioId = null) =>
        repo.ListarAsync(fecha, usuarioId);

    // =========================================================================
    // OBTENER POR ID: Obtiene un pedido específico validando propiedad si es Cliente
    // =========================================================================
    public async Task<PedidoRespuestaDto> ObtenerPorIdAsync(
        int id,
        int? usuarioActualId = null,
        string? rolUsuario = null)
    {
        var pedido = await repo.ObtenerPorIdAsync(id);
        if (pedido is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        if (string.Equals(rolUsuario, Roles.Cliente, StringComparison.OrdinalIgnoreCase)
            && (!usuarioActualId.HasValue || pedido.UsuarioId != usuarioActualId.Value))
        {
            throw new UnauthorizedAccessException("No tiene permiso para consultar este pedido."); // 403
        }

        return pedido;
    }

    // =========================================================================
    // CREAR: Aplica reglas de negocio (Local vs Domicilio/ParaLlevar) y precios de BD
    // =========================================================================
    public async Task<PedidoRespuestaDto> CrearPedidoAsync(
        CrearPedidoDto dto,
        int? usuarioId,
        string? rolUsuario = null) =>
        await CrearPedidoInternoAsync(dto, usuarioId, rolUsuario, null);

    public async Task<PedidoRespuestaDto> CrearPedidoQrAsync(
        string tokenQr,
        CrearPedidoQrDto dto)
    {
        if (string.IsNullOrWhiteSpace(tokenQr))
            throw new ArgumentException("El código QR es obligatorio.");
        if (dto is null)
            throw new ArgumentException("Los datos del pedido son obligatorios.");

        var pedido = new CrearPedidoDto(
            MesaId: null,
            Items: dto.Items,
            TipoPedido: TiposPedido.Local,
            Notas: dto.Notas);
        return await CrearPedidoInternoAsync(pedido, null, null, tokenQr);
    }

    private async Task<PedidoRespuestaDto> CrearPedidoInternoAsync(
        CrearPedidoDto dto,
        int? usuarioId,
        string? rolUsuario,
        string? tokenQr)
    {
        if (dto is null)
            throw new ArgumentException("Los datos del pedido son obligatorios."); // 400

        // 1. Validar que la lista de ítems no esté vacía y cantidades > 0
        if (dto.Items is null || dto.Items.Count == 0)
            throw new ArgumentException("El pedido debe contener al menos un plato."); // 400

        foreach (var item in dto.Items)
        {
            if (item.PlatoId <= 0)
                throw new ArgumentException("El identificador del plato debe ser mayor a 0."); // 400

            if (item.Cantidad <= 0)
                throw new ArgumentException($"La cantidad para el plato {item.PlatoId} debe ser mayor a 0."); // 400
        }

        // 2. Determinar modalidad del pedido preservando retrocompatibilidad con mesaId
        var tipoPedido = ResolverTipoPedido(dto.TipoPedido, dto.MesaId, rolUsuario);

        int? mesaIdValidado = null;
        if (tipoPedido == TiposPedido.Local)
        {
            if (tokenQr is not null)
            {
                var mesa = await mesaRepo.ObtenerPorTokenQrAsync(tokenQr);
                if (mesa is null)
                    throw new KeyNotFoundException("El código QR no existe o está desactivado.");
                if (!mesa.Activa)
                    throw new InvalidOperationException("La mesa asociada al código QR está desactivada.");
                mesaIdValidado = mesa.Id;
            }
            else
            {
                if (!dto.MesaId.HasValue || dto.MesaId.Value <= 0)
                    throw new ArgumentException("Debe especificar una mesa válida."); // 400

                var mesa = await mesaRepo.ObtenerActivaPorIdAsync(dto.MesaId.Value);
                if (mesa is null)
                    throw new KeyNotFoundException($"No existe una mesa activa con el identificador {dto.MesaId.Value}."); // 404

                mesaIdValidado = mesa.Id;
            }
        }
        else if (dto.MesaId.HasValue)
        {
            throw new ArgumentException($"Un pedido de tipo '{tipoPedido}' no debe incluir mesa."); // 400
        }

        // 3. Cargar usuario autenticado (si existe) para autocompletar contacto/entrega
        Usuario? usuario = usuarioId.HasValue
            ? await usuarioRepo.ObtenerPorIdAsync(usuarioId.Value)
            : null;

        if (string.Equals(rolUsuario, Roles.Cliente, StringComparison.OrdinalIgnoreCase) && usuario is null)
            throw new UnauthorizedAccessException("La cuenta de cliente no existe o está inactiva."); // 403

        var telefono = LimpiarTexto(dto.TelefonoContacto) ?? usuario?.Telefono;
        var direccion = LimpiarTexto(dto.DireccionEntrega) ?? usuario?.Direccion;
        var notas = LimpiarTexto(dto.Notas);

        if (telefono is not null && telefono.Length > 25)
            throw new ArgumentException("El teléfono de contacto no puede superar los 25 caracteres."); // 400
        if (direccion is not null && direccion.Length > 250)
            throw new ArgumentException("La dirección de entrega no puede superar los 250 caracteres."); // 400
        if (notas is not null && notas.Length > 300)
            throw new ArgumentException("Las notas no pueden superar los 300 caracteres."); // 400

        if (tipoPedido == TiposPedido.Domicilio)
        {
            if (string.IsNullOrWhiteSpace(telefono))
                throw new ArgumentException("El teléfono de contacto es obligatorio para pedidos a domicilio."); // 400
            if (string.IsNullOrWhiteSpace(direccion))
                throw new ArgumentException("La dirección de entrega es obligatoria para pedidos a domicilio."); // 400
        }
        else if (tipoPedido == TiposPedido.ParaLlevar && string.IsNullOrWhiteSpace(telefono))
        {
            throw new ArgumentException("El teléfono de contacto es obligatorio para pedidos para llevar."); // 400
        }

        var itemsTupla = dto.Items
            .GroupBy(i => i.PlatoId)
            .Select(g => (PlatoId: g.Key, Cantidad: g.Sum(x => x.Cantidad)))
            .ToList();
        return await repo.CrearAsync(
            mesaIdValidado,
            usuarioId,
            tipoPedido,
            telefono,
            direccion,
            notas,
            itemsTupla,
            esPedidoQr: tokenQr is not null,
            tokenQr: tokenQr);
    }

    // =========================================================================
    // CANCELAR POR CLIENTE: Permite al cliente cancelar su propio pedido si sigue Pendiente
    // =========================================================================
    public async Task<PedidoRespuestaDto> CancelarPedidoClienteAsync(int id, int? usuarioId)
    {
        if (!usuarioId.HasValue)
            throw new UnauthorizedAccessException("Usuario no identificado."); // 403

        var pedidoActual = await repo.ObtenerEntidadPorIdAsync(id);
        if (pedidoActual is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        if (pedidoActual.UsuarioId != usuarioId.Value)
            throw new UnauthorizedAccessException("No tiene permiso para cancelar este pedido."); // 403

        if (!string.Equals(pedidoActual.Estado, EstadosPedido.Pendiente, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Solo se pueden cancelar pedidos en estado '{EstadosPedido.Pendiente}'. Estado actual: '{pedidoActual.Estado}'."); // 409
        }

        var actualizado = await repo.ActualizarEstadoAsync(
            id,
            EstadosPedido.Cancelado,
            pedidoActual.Estado);
        if (actualizado is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        return actualizado;
    }

    private static string ResolverTipoPedido(string? tipoInput, int? mesaId, string? rolUsuario)
    {
        if (string.IsNullOrWhiteSpace(tipoInput))
        {
            if (mesaId.HasValue)
                return TiposPedido.Local;

            if (string.Equals(rolUsuario, Roles.Cliente, StringComparison.OrdinalIgnoreCase))
                return TiposPedido.Domicilio;

            throw new ArgumentException("Debe especificar una mesa válida."); // 400
        }

        var coincidente = TiposPedido.Todos.FirstOrDefault(t =>
            string.Equals(t, tipoInput.Trim(), StringComparison.OrdinalIgnoreCase));

        if (coincidente is null)
        {
            throw new ArgumentException(
                $"Tipo de pedido '{tipoInput}' inválido. Valores permitidos: {string.Join(", ", TiposPedido.Todos)}."); // 400
        }

        return coincidente;
    }

    private static string? LimpiarTexto(string? valor) =>
        string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

    private static readonly Dictionary<string, (string SiguienteEstado, string Accion, string[] RolesPermitidos)> TransicionesAvance =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [EstadosPedido.Pendiente] = (EstadosPedido.Confirmado, "Confirmar", [Roles.Mesero, Roles.Administrador]),
            [EstadosPedido.Confirmado] = (EstadosPedido.EnPreparacion, "Empezar", [Roles.Cocina, Roles.Administrador]),
            [EstadosPedido.EnPreparacion] = (EstadosPedido.Listo, "Listo", [Roles.Cocina, Roles.Administrador]),
            [EstadosPedido.Listo] = (EstadosPedido.Entregado, "Entregado", [Roles.Mesero, Roles.Administrador])
        };

    // =========================================================================
    // AVANZAR ESTADO: Avanza automáticamente según el estado actual y rol
    // =========================================================================
    public async Task<PedidoRespuestaDto> AvanzarEstadoAsync(int id, string? rolUsuario)
    {
        var pedidoActual = await repo.ObtenerEntidadPorIdAsync(id);
        if (pedidoActual is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        if (!TransicionesAvance.TryGetValue(pedidoActual.Estado, out var transicion))
        {
            if (string.Equals(pedidoActual.Estado, EstadosPedido.Entregado, StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "El pedido ya se encuentra en estado 'Entregado' y no puede avanzar más."); // 400
            }

            throw new ArgumentException(
                $"El pedido está en estado '{pedidoActual.Estado}', el cual no es válido para avanzar."); // 400
        }

        if (string.IsNullOrWhiteSpace(rolUsuario) ||
            !transicion.RolesPermitidos.Contains(rolUsuario.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException(
                $"El rol '{rolUsuario ?? "desconocido"}' no tiene permiso para la acción '{transicion.Accion}' (transición '{pedidoActual.Estado}' -> '{transicion.SiguienteEstado}'). Permitido solo para: {string.Join(", ", transicion.RolesPermitidos)}."); // 403
        }

        var actualizado = await repo.ActualizarEstadoAsync(
            id,
            transicion.SiguienteEstado,
            pedidoActual.Estado);
        if (actualizado is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        return actualizado;
    }

    // =========================================================================
    // CAMBIAR ESTADO: Valida transiciones, roles permitidos y ciclo de vida del pedido
    // =========================================================================
    public async Task<PedidoRespuestaDto> CambiarEstadoAsync(
        int id,
        string? nuevoEstado,
        string? rolUsuario = null)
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

        // 5. Validar flujo de transiciones permitidas y permisos por rol
        ValidarTransicion(pedidoActual.Estado, estadoCoincidente);
        ValidarRolTransicion(pedidoActual.Estado, estadoCoincidente, rolUsuario);

        var actualizado = await repo.ActualizarEstadoAsync(
            id,
            estadoCoincidente,
            pedidoActual.Estado);
        if (actualizado is null)
            throw new KeyNotFoundException($"No existe el pedido {id}."); // 404

        return actualizado;
    }

    private static readonly Dictionary<(string EstadoActual, string NuevoEstado), string[]> RolesTransicionEstado =
        new()
        {
            [(EstadosPedido.Pendiente, EstadosPedido.Confirmado)] = [Roles.Mesero, Roles.Administrador],
            [(EstadosPedido.Pendiente, EstadosPedido.Cancelado)] = [Roles.Mesero, Roles.Administrador],
            [(EstadosPedido.Confirmado, EstadosPedido.EnPreparacion)] = [Roles.Cocina, Roles.Administrador],
            [(EstadosPedido.Confirmado, EstadosPedido.Cancelado)] = [Roles.Administrador],
            [(EstadosPedido.EnPreparacion, EstadosPedido.Listo)] = [Roles.Cocina, Roles.Administrador],
            [(EstadosPedido.EnPreparacion, EstadosPedido.Cancelado)] = [Roles.Administrador],
            [(EstadosPedido.Listo, EstadosPedido.Entregado)] = [Roles.Mesero, Roles.Administrador],
            [(EstadosPedido.Listo, EstadosPedido.Cancelado)] = [Roles.Administrador],
            [(EstadosPedido.Entregado, EstadosPedido.Pagado)] = [Roles.Mesero, Roles.Administrador]
        };

    private static void ValidarTransicion(string estadoActual, string nuevoEstado)
    {
        var transiciones = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [EstadosPedido.Pendiente] = [EstadosPedido.Confirmado, EstadosPedido.Cancelado],
            [EstadosPedido.Confirmado] = [EstadosPedido.EnPreparacion, EstadosPedido.Cancelado],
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

    private static void ValidarRolTransicion(string estadoActual, string nuevoEstado, string? rolUsuario)
    {
        var actual = EstadosPedido.Todos.FirstOrDefault(e =>
            string.Equals(e, estadoActual, StringComparison.OrdinalIgnoreCase));
        var siguiente = EstadosPedido.Todos.FirstOrDefault(e =>
            string.Equals(e, nuevoEstado, StringComparison.OrdinalIgnoreCase));

        if (actual is null || siguiente is null)
            return;

        if (!RolesTransicionEstado.TryGetValue((actual, siguiente), out var rolesPermitidos))
            return;

        if (string.IsNullOrWhiteSpace(rolUsuario) ||
            !rolesPermitidos.Contains(rolUsuario.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException(
                $"El rol '{rolUsuario ?? "desconocido"}' no tiene permiso para cambiar el pedido de '{actual}' a '{siguiente}'. Permitido solo para: {string.Join(", ", rolesPermitidos)}."); // 403
        }
    }
}
