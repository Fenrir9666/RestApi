using RestApi.Entidades;

namespace RestApi.Datos
{
    public interface IMesaRepositorio
    {
        Task<List<Mesa>> ObtenerTodasAsync();
        Task<Mesa?> ObtenerPorIdAsync(int id);
        Task<bool> ExisteNumeroAsync(int numero, int idExcluir = 0);
        Task<int> AgregarAsync(Mesa m);
        Task<bool> ActualizarAsync(Mesa m);
        Task<bool> EliminarAsync(int id);
    }
}
