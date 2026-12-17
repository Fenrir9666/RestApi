namespace RestApi.Web;

using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestApi.Entidades;
using RestApi.Negocio;

public static class PedidoEndpoints
{
    public static void MapPedidoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/pedidos");

        // GET /pedidos?fecha=AAAA-MM-DD (Solo personal del restaurante)
        grupo.MapGet("/", (string? fecha, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var fechaConsulta = ParsearFecha(fecha);
                var pedidos = await s.ListarAsync(fechaConsulta);
                return Results.Ok(pedidos);
            }))
            .RequireAuthorization("Personal");

        // GET /pedidos/mis-pedidos?fecha=AAAA-MM-DD (Historial propio del cliente)
        grupo.MapGet("/mis-pedidos", (string? fecha, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (usuarioId, _) = ObtenerUsuarioActual(user);
                if (!usuarioId.HasValue)
                    return Results.Unauthorized();

                var fechaConsulta = ParsearFecha(fecha);
                var pedidos = await s.ListarAsync(fechaConsulta, usuarioId.Value);
                return Results.Ok(pedidos);
            }))
            .RequireAuthorization("Cliente");

        // GET /pedidos/{id:int} (Personal ve cualquiera; Cliente solo los suyos)
        grupo.MapGet("/{id:int}", (int id, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (usuarioId, rolUsuario) = ObtenerUsuarioActual(user);
                var pedido = await s.ObtenerPorIdAsync(id, usuarioId, rolUsuario);
                return Results.Ok(pedido);
            }))
            .RequireAuthorization("PersonalOCliente");

        // POST /pedidos (Personal en local o Cliente en local/domicilio/para llevar)
        grupo.MapPost("/", (CrearPedidoDto dto, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (usuarioId, rolUsuario) = ObtenerUsuarioActual(user);
                var nuevoPedido = await s.CrearPedidoAsync(dto, usuarioId, rolUsuario);
                return Results.Created($"/pedidos/{nuevoPedido.Id}", nuevoPedido);
            }))
            .RequireAuthorization("PersonalOCliente");

        // POST /pedidos/qr/{tokenQr} (Pedido público; la mesa se resuelve por token, no por MesaId)
        grupo.MapPost("/qr/{tokenQr}", (string tokenQr, CrearPedidoQrDto dto, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var nuevoPedido = await s.CrearPedidoQrAsync(tokenQr, dto);
                return Results.Created($"/pedidos/{nuevoPedido.Id}", nuevoPedido);
            }))
            .AllowAnonymous();

        // PATCH /pedidos/{id:int}/avanzar (Solo personal según transición)
        grupo.MapPatch("/{id:int}/avanzar", (int id, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (_, rolUsuario) = ObtenerUsuarioActual(user);
                var pedidoActualizado = await s.AvanzarEstadoAsync(id, rolUsuario);
                return Results.Ok(pedidoActualizado);
            }))
            .RequireAuthorization("Personal");

        // PATCH /pedidos/{id:int}/estado (Personal autorizado según transición)
        grupo.MapPatch("/{id:int}/estado", (int id, CambiarEstadoPedidoDto dto, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (_, rolUsuario) = ObtenerUsuarioActual(user);
                var pedidoActualizado = await s.CambiarEstadoAsync(id, dto.Estado, rolUsuario);
                return Results.Ok(pedidoActualizado);
            }))
            .RequireAuthorization("Personal");

        // PATCH /pedidos/{id:int}/cancelar (Cliente cancela su propio pedido si está Pendiente)
        grupo.MapPatch("/{id:int}/cancelar", (int id, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var (usuarioId, _) = ObtenerUsuarioActual(user);
                var pedidoCancelado = await s.CancelarPedidoClienteAsync(id, usuarioId);
                return Results.Ok(pedidoCancelado);
            }))
            .RequireAuthorization("Cliente");
    }

    private static (int? UsuarioId, string? Rol) ObtenerUsuarioActual(ClaimsPrincipal user)
    {
        var claimSub = user.FindFirstValue("sub")
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        int? usuarioId = int.TryParse(claimSub, out var id) ? id : null;

        var rolUsuario = user.FindFirstValue("role")
            ?? user.FindFirstValue(ClaimTypes.Role);

        return (usuarioId, rolUsuario);
    }

    private static DateOnly? ParsearFecha(string? fecha)
    {
        if (string.IsNullOrWhiteSpace(fecha))
            return null;

        if (!DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", out var parsedDate))
        {
            throw new ArgumentException(
                "El formato de fecha es inválido. Debe usar el formato AAAA-MM-DD (por ejemplo: 2026-11-27).");
        }

        return parsedDate;
    }
}
