using Microsoft.EntityFrameworkCore;
using RestApi.Datos;
using RestApi.Entidades;
using System.Security.Cryptography;

namespace RestApi.Negocio
{
    public class MesaServicio(IMesaRepositorio repo)
    {
        public Task<List<Mesa>> ListarAsync() =>
            repo.ObtenerTodasAsync();

        public async Task<Mesa> ObtenerAsync(int id) =>
            await repo.ObtenerPorIdAsync(id)
            ?? throw new KeyNotFoundException(
                   $"No existe la mesa {id}.");

        public async Task<MesaQrPublicaDto> ObtenerMesaQrPublicaAsync(string tokenQr)
        {
            var mesa = await repo.ObtenerPorTokenQrAsync(tokenQr);
            if (mesa is null || !mesa.Activa)
                throw new KeyNotFoundException("El código QR no existe o está desactivado.");

            return new MesaQrPublicaDto(mesa.Id, mesa.Numero, mesa.Capacidad);
        }

        public async Task<MesaQrInfoDto> ObtenerInfoQrAsync(int id, string urlBase)
        {
            var mesa = await ObtenerAsync(id);
            var url = $"{urlBase.TrimEnd('/')}?qrToken={Uri.EscapeDataString(mesa.TokenQr)}";
            return new MesaQrInfoDto(mesa.Id, mesa.Numero, mesa.Activa, mesa.TokenQr, url);
        }

        public async Task<int> CrearAsync(Mesa m)
        {
            await ValidarAsync(m);
            m.Activa = true;
            m.TokenQr = await GenerarTokenQrAsync();
            return await repo.AgregarAsync(m);
        }

        public async Task ActualizarAsync(Mesa m)
        {
            await ValidarAsync(m);
            if (!await repo.ActualizarAsync(m))
                throw new KeyNotFoundException(
                    $"No existe la mesa {m.Id}.");
        }

        public async Task CambiarEstadoAsync(int id, bool activa)
        {
            if (!await repo.CambiarEstadoAsync(id, activa))
                throw new KeyNotFoundException($"No existe la mesa {id}.");
        }

        public async Task EliminarAsync(int id)
        {
            if (await repo.TienePedidosAsync(id))
                throw new InvalidOperationException($"La mesa {id} tiene pedidos asociados.");

            try
            {
                if (!await repo.EliminarAsync(id))
                    throw new KeyNotFoundException(
                        $"No existe la mesa {id}.");
            }
            catch (DbUpdateException)
            {   // tiene pedidos
                throw new InvalidOperationException(
                    $"La mesa {id} tiene pedidos.");
            }
        }

        private async Task ValidarAsync(Mesa m)
        {
            if (m.Numero <= 0) throw new ArgumentException(
                "El número de mesa debe ser mayor a 0.");
            if (m.Capacidad is < 1 or > 20) throw new ArgumentException(
                "La capacidad va de 1 a 20 personas.");
            if (await repo.ExisteNumeroAsync(m.Numero, m.Id))
                throw new InvalidOperationException(
                    $"Ya existe la mesa {m.Numero}.");
        }

        private async Task<string> GenerarTokenQrAsync()
        {
            for (var intento = 0; intento < 5; intento++)
            {
                var bytes = RandomNumberGenerator.GetBytes(32);
                var token = Convert.ToBase64String(bytes)
                    .TrimEnd('=')
                    .Replace('+', '-')
                    .Replace('/', '_');
                if (!await repo.ExisteTokenQrAsync(token))
                    return token;
            }

            throw new InvalidOperationException("No se pudo generar un token QR único.");
        }
    }
}