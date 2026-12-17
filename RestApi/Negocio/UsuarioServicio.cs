// Negocio/UsuarioServicio.cs
using Microsoft.EntityFrameworkCore;
using RestApi.Datos;
using RestApi.Entidades;

namespace RestApi.Negocio;

public class UsuarioServicio(IUsuarioRepositorio repo)
{
    public async Task<List<UsuarioDto>> ListarAsync(
        string? busqueda = null,
        string? rol = null,
        bool? activo = null)
    {
        var rolNormalizado = string.IsNullOrWhiteSpace(rol)
            ? null
            : ValidarRol(rol, Roles.Todos);

        var usuarios = await repo.ListarAsync(busqueda, rolNormalizado, activo);
        return usuarios.Select(ADto).ToList();
    }

    public async Task<UsuarioDto> ObtenerPorIdAdminAsync(int id)
    {
        var u = await repo.ObtenerPorIdAsync(id, incluirInactivos: true)
            ?? throw new KeyNotFoundException($"No existe el usuario {id}.");

        return ADto(u);
    }

    public async Task<UsuarioDto> RegistrarAsync(RegistroUsuario r)
    {
        if (r is null)
            throw new ArgumentException("Los datos del usuario son obligatorios.");

        var rol = ValidarRol(r.Rol, Roles.Internos);

        var u = await CrearUsuarioAsync(
            r.Nombre, r.Correo, r.Password, rol,
            r.Telefono, r.Direccion, contactoObligatorio: false);

        return ADto(u);
    }

    public async Task<UsuarioDto> RegistrarAdminAsync(RegistroUsuario r)
    {
        if (r is null)
            throw new ArgumentException("Los datos del usuario son obligatorios.");

        var rol = ValidarRol(r.Rol, Roles.Todos);

        var u = await CrearUsuarioAsync(
            r.Nombre, r.Correo, r.Password, rol,
            r.Telefono, r.Direccion, contactoObligatorio: false);

        return ADto(u);
    }

    internal async Task<Usuario> RegistrarClienteEntidadAsync(RegistroClienteRequest r) =>
        await CrearUsuarioAsync(
            r.Nombre, r.Correo, r.Password, Roles.Cliente,
            r.Telefono, r.Direccion, contactoObligatorio: true);

    public async Task<UsuarioDto> ObtenerPerfilAsync(int usuarioId)
    {
        var u = await repo.ObtenerPorIdAsync(usuarioId)
            ?? throw new KeyNotFoundException($"No existe el usuario {usuarioId}.");

        return ADto(u);
    }

    public async Task<UsuarioDto> ActualizarPerfilAsync(int usuarioId, ActualizarPerfilRequest r)
    {
        var u = await repo.ObtenerPorIdAsync(usuarioId)
            ?? throw new KeyNotFoundException($"No existe el usuario {usuarioId}.");

        var nombre = ValidarNombre(r.Nombre);
        var esCliente = string.Equals(u.Rol, Roles.Cliente, StringComparison.OrdinalIgnoreCase);
        var (telefono, direccion) = ValidarContacto(r.Telefono, r.Direccion, esCliente);

        u.Nombre = nombre;
        u.Telefono = telefono;
        u.Direccion = direccion;

        await repo.ActualizarAsync(u);
        return ADto(u);
    }

    public async Task<UsuarioDto> ActualizarAdminAsync(int id, ActualizarUsuarioRequest r)
    {
        if (r is null)
            throw new ArgumentException("Los datos del usuario son obligatorios.");

        var u = await repo.ObtenerPorIdAsync(id, incluirInactivos: true)
            ?? throw new KeyNotFoundException($"No existe el usuario {id}.");

        var nombre = ValidarNombre(r.Nombre);
        var correo = await ValidarCorreoUnicoAsync(r.Correo, excluirId: id);
        var rol = ValidarRol(r.Rol, Roles.Todos);
        var (telefono, direccion) = ValidarContacto(r.Telefono, r.Direccion, contactoObligatorio: false);

        if (u.Activo && EsAdministrador(u.Rol) && !EsAdministrador(rol))
        {
            await AsegurarOtroAdministradorActivoAsync(
                id,
                "No se puede cambiar el rol porque el sistema no puede quedar sin administradores activos.");
        }

        u.Nombre = nombre;
        u.Correo = correo;
        u.Rol = rol;
        u.Telefono = telefono;
        u.Direccion = direccion;

        await repo.ActualizarAsync(u);
        return ADto(u);
    }

    public async Task<UsuarioDto> CambiarEstadoAsync(int id, bool activo, int adminActualId)
    {
        var u = await repo.ObtenerPorIdAsync(id, incluirInactivos: true)
            ?? throw new KeyNotFoundException($"No existe el usuario {id}.");

        if (!activo)
        {
            if (id == adminActualId)
                throw new InvalidOperationException("No puedes desactivar tu propia cuenta de administrador.");

            if (u.Activo && EsAdministrador(u.Rol))
            {
                await AsegurarOtroAdministradorActivoAsync(
                    id,
                    "No se puede desactivar el usuario porque el sistema no puede quedar sin administradores activos.");
            }
        }

        if (u.Activo != activo)
        {
            u.Activo = activo;
            await repo.ActualizarAsync(u);
        }

        return ADto(u);
    }

    public async Task EliminarAsync(int id, int adminActualId)
    {
        var u = await repo.ObtenerPorIdAsync(id, incluirInactivos: true)
            ?? throw new KeyNotFoundException($"No existe el usuario {id}.");

        if (id == adminActualId)
        {
            throw new InvalidOperationException(
                "No puedes eliminar tu propia cuenta de administrador.");
        }

        if (u.Activo && EsAdministrador(u.Rol))
        {
            await AsegurarOtroAdministradorActivoAsync(
                id,
                "No se puede eliminar el usuario porque el sistema no puede quedar sin administradores activos.");
        }

        if (await repo.TienePedidosAsync(id))
        {
            throw new InvalidOperationException(
                "No se puede eliminar el usuario porque tiene pedidos asociados. Desactívalo en su lugar para conservar el historial.");
        }

        try
        {
            if (!await repo.EliminarAsync(id))
                throw new KeyNotFoundException($"No existe el usuario {id}.");
        }
        catch (DbUpdateException)
        {
            throw new InvalidOperationException(
                "No se puede eliminar el usuario porque tiene registros asociados. Desactívalo en su lugar para conservar el historial.");
        }
    }

    private async Task<Usuario> CrearUsuarioAsync(
        string nombreInput,
        string correoInput,
        string? password,
        string rol,
        string? telefonoInput,
        string? direccionInput,
        bool contactoObligatorio)
    {
        var nombre = ValidarNombre(nombreInput);
        var correo = await ValidarCorreoUnicoAsync(correoInput);

        if (string.IsNullOrEmpty(password) || password.Length < 8)
            throw new ArgumentException("Mínimo 8 caracteres.");

        var (telefono, direccion) = ValidarContacto(
            telefonoInput, direccionInput, contactoObligatorio);

        var u = new Usuario
        {
            Nombre = nombre,
            Correo = correo,
            Rol = rol,
            Activo = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Telefono = telefono,
            Direccion = direccion
        };
        await repo.AgregarAsync(u);
        return u;
    }

    private async Task<string> ValidarCorreoUnicoAsync(string? correoInput, int? excluirId = null)
    {
        if (string.IsNullOrWhiteSpace(correoInput))
            throw new ArgumentException("El correo no es válido.");

        // Normalizar: ANA@itq.ec y ana@itq.ec son el mismo
        var correo = correoInput.Trim().ToLower();
        var arroba = correo.IndexOf('@');
        if (arroba <= 0 || arroba == correo.Length - 1 || correo.Contains(' '))
            throw new ArgumentException("El correo no es válido.");
        if (correo.Length > 150)
            throw new ArgumentException("El correo no puede superar los 150 caracteres.");

        if (await repo.ExisteCorreoAsync(correo, excluirId))
            throw new InvalidOperationException("Ese correo ya está registrado."); // 409

        return correo;
    }

    private static string ValidarRol(string? rolInput, string[] rolesPermitidos)
    {
        if (string.IsNullOrWhiteSpace(rolInput))
            throw new ArgumentException($"Rol válido: {string.Join(", ", rolesPermitidos)}.");

        var limpio = rolInput.Trim();
        var coincidente = rolesPermitidos.FirstOrDefault(r =>
            string.Equals(r, limpio, StringComparison.OrdinalIgnoreCase));

        return coincidente ?? throw new ArgumentException(
            $"Rol válido: {string.Join(", ", rolesPermitidos)}.");
    }

    private static bool EsAdministrador(string rol) =>
        string.Equals(rol, Roles.Administrador, StringComparison.OrdinalIgnoreCase);

    private async Task AsegurarOtroAdministradorActivoAsync(int excluirId, string mensajeError)
    {
        if (await repo.ContarAdministradoresActivosAsync(excluirId) == 0)
            throw new InvalidOperationException(mensajeError);
    }

    private static string ValidarNombre(string? nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre es obligatorio.");

        var limpio = nombre.Trim();
        if (limpio.Length > 100)
            throw new ArgumentException("El nombre no puede superar los 100 caracteres.");

        return limpio;
    }

    private static (string? Telefono, string? Direccion) ValidarContacto(
        string? telefonoInput, string? direccionInput, bool contactoObligatorio)
    {
        var telefono = string.IsNullOrWhiteSpace(telefonoInput) ? null : telefonoInput.Trim();
        var direccion = string.IsNullOrWhiteSpace(direccionInput) ? null : direccionInput.Trim();

        if (contactoObligatorio && telefono is null)
            throw new ArgumentException("El teléfono es obligatorio.");
        if (contactoObligatorio && direccion is null)
            throw new ArgumentException("La dirección es obligatoria.");
        if (telefono is not null && telefono.Length > 25)
            throw new ArgumentException("El teléfono no puede superar los 25 caracteres.");
        if (direccion is not null && direccion.Length > 250)
            throw new ArgumentException("La dirección no puede superar los 250 caracteres.");

        return (telefono, direccion);
    }

    // Convierte la entidad en DTO: el hash se queda aquí
    public static UsuarioDto ADto(Usuario u) =>
        new(u.Id, u.Nombre, u.Correo, u.Rol, u.Telefono, u.Direccion, u.Activo);
}