// Negocio/UsuarioServicio.cs
using RestApi.Datos;
using RestApi.Entidades;

namespace RestApi.Negocio;

public class UsuarioServicio(IUsuarioRepositorio repo)
{
    public async Task<List<UsuarioDto>> ListarAsync() =>
        (await repo.ListarAsync()).Select(ADto).ToList();

    public async Task<UsuarioDto> RegistrarAsync(RegistroUsuario r)
    {
        if (!Roles.Internos.Contains(r.Rol))
            throw new ArgumentException(
                "Rol válido: Administrador, Mesero o Cocina.");

        var u = await CrearUsuarioAsync(
            r.Nombre, r.Correo, r.Password, r.Rol,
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

        if (string.IsNullOrWhiteSpace(correoInput) || !correoInput.Contains('@'))
            throw new ArgumentException("El correo no es válido.");
        if (password is null || password.Length < 8)
            throw new ArgumentException("Mínimo 8 caracteres.");

        var (telefono, direccion) = ValidarContacto(
            telefonoInput, direccionInput, contactoObligatorio);

        // Normalizar: ANA@itq.ec y ana@itq.ec son el mismo
        var correo = correoInput.Trim().ToLower();
        if (await repo.ExisteCorreoAsync(correo))
            throw new InvalidOperationException(
                "Ese correo ya está registrado.");      // 409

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
        new(u.Id, u.Nombre, u.Correo, u.Rol, u.Telefono, u.Direccion);
}