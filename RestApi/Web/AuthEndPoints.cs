// Web/AuthEndpoints.cs
using System.Security.Claims;
using RestApi.Entidades;
using RestApi.Negocio;

namespace RestApi.Web;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(
        this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/auth");

        // LOGIN: público → 200 con el token, o 401
        g.MapPost("/login", (LoginRequest r, AuthServicio s) =>
            Respuestas.Manejar(async () =>
                await s.LoginAsync(r) is { } res
                    ? Results.Ok(res)
                    : Results.Unauthorized()));
        // …dentro de MapAuthEndpoints

        // REGISTRO: solo el administrador crea cuentas (incluye personal)
        g.MapPost("/registro", (RegistroUsuario r, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var u = await s.RegistrarAsync(r);
                return Results.Created($"/usuarios/{u.Id}", u);
            }))
         .RequireAuthorization("SoloAdmin");

        // REGISTRO CLIENTE: público, asigna rol "Cliente" fijo en servidor y devuelve JWT
        g.MapPost("/registro-cliente", (RegistroClienteRequest r, AuthServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var res = await s.RegistrarClienteAsync(r);
                return Results.Created("/auth/yo", res);
            }))
         .AllowAnonymous();

        // YO: ¿quién soy según mi token? (incluye teléfono y dirección actuales)
        g.MapGet("/yo", (ClaimsPrincipal user, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var claimSub = user.FindFirstValue("sub")
                    ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(claimSub, out var userId))
                    return Results.Unauthorized();

                var perfil = await s.ObtenerPerfilAsync(userId);
                return Results.Ok(perfil);
            }))
         .RequireAuthorization();

        // PERFIL: actualizar nombre y datos de contacto/entrega propios
        g.MapPut("/perfil", (ActualizarPerfilRequest r, ClaimsPrincipal user, UsuarioServicio s) =>
            Respuestas.Manejar(async () =>
            {
                var claimSub = user.FindFirstValue("sub")
                    ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(claimSub, out var userId))
                    return Results.Unauthorized();

                var actualizado = await s.ActualizarPerfilAsync(userId, r);
                return Results.Ok(actualizado);
            }))
         .RequireAuthorization();
    }   // fin de MapAuthEndpoints
}   // fin de AuthEndpoints