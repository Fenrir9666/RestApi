using QRCoder;
using RestApi.Entidades;
using RestApi.Negocio;

namespace RestApi.Web
{
    public static class MesaEndpoints
    {
        public static void MapMesaEndpoints(
            this IEndpointRouteBuilder app)
        {
            var g = app.MapGroup("/mesas")
           .RequireAuthorization("SoloAdmin");

            g.MapGet("", (MesaServicio s) =>
                Respuestas.Manejar(async () =>
                    Results.Ok(await s.ListarAsync())));

            g.MapGet("/{id:int}", (int id, MesaServicio s) =>
                Respuestas.Manejar(async () =>
                    Results.Ok(await s.ObtenerAsync(id))));

            g.MapPost("", (Mesa m, MesaServicio s) =>
                Respuestas.Manejar(async () =>
                {
                    m.Id = await s.CrearAsync(m);
                    return Results.Created($"/mesas/{m.Id}", m);
                }));

            g.MapPut("/{id:int}", (int id, Mesa m, MesaServicio s) =>
                Respuestas.Manejar(async () =>
                {
                    m.Id = id;
                    await s.ActualizarAsync(m);
                    return Results.Ok(m);
                }));

            g.MapPatch("/{id:int}/estado", (
                int id,
                CambiarEstadoMesaDto dto,
                MesaServicio s) =>
                Respuestas.Manejar(async () =>
                {
                    await s.CambiarEstadoAsync(id, dto.Activa);
                    return Results.NoContent();
                }));

            g.MapDelete("/{id:int}", (int id, MesaServicio s) =>
                Respuestas.Manejar(async () =>
                {
                    await s.EliminarAsync(id);
                    return Results.NoContent();
                }));

            g.MapGet("/qr/{tokenQr}", (string tokenQr, MesaServicio s) =>
                Respuestas.Manejar(async () =>
                    Results.Ok(await s.ObtenerMesaQrPublicaAsync(tokenQr))))
                .AllowAnonymous();

            app.MapGet("/mesas/{id:int}/qr/info", (int id, MesaServicio s, IConfiguration cfg) =>
                Respuestas.Manejar(async () =>
                {
                    var urlBase = cfg["App:UrlMenu"]
                        ?? throw new InvalidOperationException("Falta configurar App:UrlMenu.");
                    return Results.Ok(await s.ObtenerInfoQrAsync(id, urlBase));
                }))
                .RequireAuthorization("SoloAdmin");

            app.MapGet("/mesas/{id:int}/qr", (int id, MesaServicio s, IConfiguration cfg) =>
                Respuestas.Manejar(async () =>
                {
                    var urlBase = cfg["App:UrlMenu"]
                        ?? throw new InvalidOperationException("Falta configurar App:UrlMenu.");
                    var qr = await s.ObtenerInfoQrAsync(id, urlBase);

                    using var gen = new QRCodeGenerator();
                    using var datos = gen.CreateQrCode(qr.Url, QRCodeGenerator.ECCLevel.Q);
                    var png = new PngByteQRCode(datos).GetGraphic(10);

                    return Results.File(png, "image/png", $"mesa-{qr.NumeroMesa}.png");
                }))
                .RequireAuthorization("SoloAdmin");
        }
    }
}
