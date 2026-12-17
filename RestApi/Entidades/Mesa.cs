using Microsoft.EntityFrameworkCore;

namespace RestApi.Entidades
{
    public class Mesa
    {
        public int Id { get; set; }
        public int Numero { get; set; }
        public int Capacidad { get; set; }
        public bool Activa { get; set; } = true;
        public string TokenQr { get; set; } = "";
    }

    public record CambiarEstadoMesaDto(bool Activa);

    public record MesaQrInfoDto(
        int MesaId,
        int NumeroMesa,
        bool Activa,
        string TokenQr,
        string Url);

    public record MesaQrPublicaDto(int MesaId, int NumeroMesa, int Capacidad);
}

