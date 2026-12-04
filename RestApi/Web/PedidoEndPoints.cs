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
        var grupo = app.MapGroup("/pedidos")
                       .RequireAuthorization("Personal");

        // GET /pedidos?fecha=AAAA-MM-DD
        grupo.MapGet("/", (string? fecha, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                DateOnly? fechaConsulta = null;
                if (!string.IsNullOrWhiteSpace(fecha))
                {
                    if (!DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", out var parsedDate))
                    {
                        throw new ArgumentException(
                            "El formato de fecha es inválido. Debe usar el formato AAAA-MM-DD (por ejemplo: 2026-11-27).");
                    }
                    fechaConsulta = parsedDate;
                }

                var pedidos = await s.ListarAsync(fechaConsulta);
                return Results.Ok(pedidos);
            }));

        // GET /pedidos/{id:int}
        grupo.MapGet("/{id:int}", (int id, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var pedido = await s.ObtenerPorIdAsync(id);
                return Results.Ok(pedido);
            }));

        // POST /pedidos
        grupo.MapPost("/", (CrearPedidoDto dto, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var claimSub = user.FindFirstValue("sub")
                    ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

                int? usuarioId = int.TryParse(claimSub, out var id) ? id : null;

                var nuevoPedido = await s.CrearPedidoAsync(dto, usuarioId);
                return Results.Created($"/pedidos/{nuevoPedido.Id}", nuevoPedido);
            }));

        // PATCH /pedidos/{id:int}/avanzar (Endpoint principal: avanza automáticamente según rol)
        grupo.MapPatch("/{id:int}/avanzar", (int id, ClaimsPrincipal user, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var rolUsuario = user.FindFirstValue("role")
                    ?? user.FindFirstValue(ClaimTypes.Role);

                var pedidoActualizado = await s.AvanzarEstadoAsync(id, rolUsuario);
                return Results.Ok(pedidoActualizado);
            }));

        // PATCH /pedidos/{id:int}/estado (Compatibilidad)
        grupo.MapPatch("/{id:int}/estado", (int id, CambiarEstadoPedidoDto dto, PedidoServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var pedidoActualizado = await s.CambiarEstadoAsync(id, dto.Estado);
                return Results.Ok(pedidoActualizado);
            }));
    }
}
