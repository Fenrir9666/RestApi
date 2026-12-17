
// Datos / IUsuarioRepositorio.cs
using RestApi.Entidades;

namespace RestApi.Datos;

// El contrato: QUÉ sabe hacer el repositorio de usuarios
public interface IUsuarioRepositorio
{
    Task<List<Usuario>> ListarAsync(string? busqueda = null, string? rol = null, bool? activo = null);
    Task<Usuario?> ObtenerPorIdAsync(int id, bool incluirInactivos = false);
    Task<bool> EstaActivoAsync(int id);
    Task<Usuario?> ObtenerPorCorreoAsync(string correo);
    Task<bool> ExisteCorreoAsync(string correo, int? excluirId = null);
    Task<int> ContarAdministradoresActivosAsync(int? excluirId = null);
    Task<bool> TienePedidosAsync(int usuarioId);
    Task AgregarAsync(Usuario u);
    Task ActualizarAsync(Usuario u);
    Task<bool> EliminarAsync(int id);
}