// Web/UsuarioEndpoints.cs · versión de hoy
using RestApi.Negocio;

namespace RestApi.Web;

public static class UsuarioEndpoints
{
    public static void MapUsuarioEndpoints(
        this IEndpointRouteBuilder app)
    {
        // Todo /usuarios es ahora solo del administrador
        var g = app.MapGroup("/usuarios")
                   .RequireAuthorization("SoloAdmin");

        // GET /usuarios → 200 · sin token 401 · otro rol 403
        g.MapGet("", (UsuarioServicio s) =>
            Respuestas.Manejar(async () => Results.Ok(await s.ListarAsync())));

        // El POST de ayer se mudó a /auth/registro
    }
}