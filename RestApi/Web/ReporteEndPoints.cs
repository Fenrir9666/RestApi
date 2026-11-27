namespace RestApi.Web;

using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using RestApi.Negocio;

public static class ReporteEndpoints
{
    public static void MapReporteEndpoints(this IEndpointRouteBuilder app)
    {
        var grupo = app.MapGroup("/reportes");

        // GET /reportes/dia?fecha=AAAA-MM-DD
        grupo.MapGet("/dia", (string? fecha, ReporteServicio s) =>
            Respuestas.Manejar(async () =>
            {
                DateOnly fechaConsulta;

                // Si no se envía fecha, se usa la fecha de hoy
                if (string.IsNullOrWhiteSpace(fecha))
                {
                    fechaConsulta = DateOnly.FromDateTime(DateTime.Today);
                }
                else
                {
                    // Valida formato estricto AAAA-MM-DD
                    if (!DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", out fechaConsulta))
                    {
                        throw new ArgumentException("El formato de fecha es inválido. Debe usar el formato AAAA-MM-DD (por ejemplo: 2026-11-26).");
                    }
                }

                // Obtiene y retorna el reporte diario
                var reporte = await s.ObtenerReporteDiaAsync(fechaConsulta);
                return Results.Ok(reporte);
            }))
            .RequireAuthorization("SoloAdmin");
    }
}
