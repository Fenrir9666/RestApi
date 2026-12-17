// Web/UsuarioEndPoints.cs
using System.Security.Claims;
using RestApi.Entidades;
using RestApi.Negocio;

namespace RestApi.Web;

public static class UsuarioEndpoints
{
    public static void MapUsuarioEndpoints(
        this IEndpointRouteBuilder app)
    {
        // Todo /usuarios es solo del administrador (401 sin token/inactivo, 403 otro rol)
        var g = app.MapGroup("/usuarios")
                   .RequireAuthorization("SoloAdmin");

        // GET /usuarios?busqueda=&rol=&activo= → 200
        g.MapGet("", (string? busqueda, string? rol, bool? activo, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
                Results.Ok(await s.ListarAsync(busqueda, rol, activo))));

        // GET /usuarios/{id} → 200 / 404
        g.MapGet("/{id:int}", (int id, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
                Results.Ok(await s.ObtenerPorIdAdminAsync(id))));

        // POST /usuarios → 201 (permite Roles.Todos)
        g.MapPost("", (RegistroUsuario r, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var u = await s.RegistrarAdminAsync(r);
                return Results.Created($"/usuarios/{u.Id}", u);
            }));

        // PUT /usuarios/{id} → 200 / 400 / 404 / 409
        g.MapPut("/{id:int}", (int id, ActualizarUsuarioRequest r, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
                Results.Ok(await s.ActualizarAdminAsync(id, r))));

        // PATCH /usuarios/{id}/estado → 200 / 404 / 409
        g.MapPatch("/{id:int}/estado", (
            int id,
            CambiarEstadoUsuarioRequest r,
            ClaimsPrincipal user,
            UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var adminActualId = ObtenerUsuarioActualId(user);
                if (!adminActualId.HasValue)
                    return Results.Unauthorized();

                return Results.Ok(await s.CambiarEstadoAsync(id, r.Activo, adminActualId.Value));
            }));

        // DELETE /usuarios/{id} → 204 / 404 / 409
        g.MapDelete("/{id:int}", (int id, ClaimsPrincipal user, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var adminActualId = ObtenerUsuarioActualId(user);
                if (!adminActualId.HasValue)
                    return Results.Unauthorized();

                await s.EliminarAsync(id, adminActualId.Value);
                return Results.NoContent();
            }));
    }

    private static int? ObtenerUsuarioActualId(ClaimsPrincipal user)
    {
        var claimSub = user.FindFirstValue("sub")
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(claimSub, out var id) ? id : null;
    }
}