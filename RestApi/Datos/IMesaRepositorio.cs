using RestApi.Entidades;

namespace RestApi.Datos
{
    public interface IMesaRepositorio
    {
        Task<List<Mesa>> ObtenerTodasAsync();
        Task<Mesa?> ObtenerPorIdAsync(int id);
        Task<Mesa?> ObtenerActivaPorIdAsync(int id);
        Task<Mesa?> ObtenerPorTokenQrAsync(string tokenQr);
        Task<bool> ExisteTokenQrAsync(string tokenQr);
        Task<bool> ExisteNumeroAsync(int numero, int idExcluir = 0);
        Task<bool> TienePedidosAsync(int id);
        Task<int> AgregarAsync(Mesa m);
        Task<bool> ActualizarAsync(Mesa m);
        Task<bool> CambiarEstadoAsync(int id, bool activa);
        Task<bool> EliminarAsync(int id);
    }
}
