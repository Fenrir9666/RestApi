
// Datos / IUsuarioRepositorio.cs
using RestApi.Entidades;

namespace RestApi.Datos;

// El contrato: QUÉ sabe hacer el repositorio de usuarios
public interface IUsuarioRepositorio
{
    Task<List<Usuario>> ListarAsync();
    Task<Usuario?> ObtenerPorIdAsync(int id);
    Task<bool> EstaActivoAsync(int id);
    Task<Usuario?> ObtenerPorCorreoAsync(string correo);
    Task<bool> ExisteCorreoAsync(string correo);
    Task AgregarAsync(Usuario u);
    Task ActualizarAsync(Usuario u);
}