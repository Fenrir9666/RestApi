// Datos/UsuarioRepositorio.cs
using Microsoft.EntityFrameworkCore;
using RestApi.Entidades;

namespace RestApi.Datos;

public class UsuarioRepositorio(RestauranteContext db)
    : IUsuarioRepositorio
{
    public Task<List<Usuario>> ListarAsync(
        string? busqueda = null,
        string? rol = null,
        bool? activo = null)
    {
        IQueryable<Usuario> query = db.Usuarios.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(busqueda))
        {
            var termino = busqueda.Trim();
            query = query.Where(u =>
                u.Nombre.Contains(termino) ||
                u.Correo.Contains(termino));
        }

        if (!string.IsNullOrWhiteSpace(rol))
        {
            var rolLimpio = rol.Trim();
            query = query.Where(u => u.Rol == rolLimpio);
        }

        if (activo.HasValue)
        {
            query = query.Where(u => u.Activo == activo.Value);
        }

        return query.OrderBy(u => u.Nombre).ToListAsync();
    }

    public Task<Usuario?> ObtenerPorIdAsync(int id, bool incluirInactivos = false) =>
        incluirInactivos
            ? db.Usuarios.FirstOrDefaultAsync(u => u.Id == id)
            : db.Usuarios.FirstOrDefaultAsync(u => u.Id == id && u.Activo);

    public Task<bool> EstaActivoAsync(int id) =>
        db.Usuarios.AsNoTracking().AnyAsync(
            u => u.Id == id && u.Activo);

    public Task<Usuario?> ObtenerPorCorreoAsync(string correo) =>
        db.Usuarios.FirstOrDefaultAsync(
            u => u.Correo == correo && u.Activo);

    public Task<bool> ExisteCorreoAsync(string correo, int? excluirId = null) =>
        db.Usuarios.AnyAsync(u =>
            u.Correo == correo && (!excluirId.HasValue || u.Id != excluirId.Value));

    public Task<int> ContarAdministradoresActivosAsync(int? excluirId = null) =>
        db.Usuarios.AsNoTracking().CountAsync(u =>
            u.Activo &&
            u.Rol == Roles.Administrador &&
            (!excluirId.HasValue || u.Id != excluirId.Value));

    public Task<bool> TienePedidosAsync(int usuarioId) =>
        db.Pedidos.AsNoTracking().AnyAsync(p => p.UsuarioId == usuarioId);

    public async Task AgregarAsync(Usuario u)
    {
        db.Usuarios.Add(u);
        await db.SaveChangesAsync();
    }

    public async Task ActualizarAsync(Usuario u)
    {
        db.Usuarios.Update(u);
        await db.SaveChangesAsync();
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var usuario = await db.Usuarios.FindAsync(id);
        if (usuario is null) return false;
        db.Usuarios.Remove(usuario);
        await db.SaveChangesAsync();
        return true;
    }
}