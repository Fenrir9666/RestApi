// Entidades/UsuarioDtos.cs
namespace RestApi.Entidades;

// Lo que ENTRA al registrar (administrador)
public record RegistroUsuario(
    string Nombre, string Correo,
    string Password, string Rol,
    string? Telefono = null, string? Direccion = null);

// Lo que ENTRA al auto-registro público de clientes (el rol se fija en servidor)
public record RegistroClienteRequest(
    string Nombre, string Correo,
    string Password, string Telefono,
    string Direccion);

// Lo que ENTRA al actualizar el perfil de contacto/entrega del usuario autenticado
public record ActualizarPerfilRequest(
    string Nombre, string? Telefono, string? Direccion);

// Lo que ENTRA al actualizar datos básicos y/o rol de un usuario (administrador)
public record ActualizarUsuarioRequest(
    string Nombre, string Correo, string Rol,
    string? Telefono = null, string? Direccion = null);

// Lo que ENTRA al activar o desactivar un usuario (administrador)
public record CambiarEstadoUsuarioRequest(bool Activo);

// Lo que SALE de la API: sin PasswordHash
public record UsuarioDto(
    int Id, string Nombre, string Correo, string Rol,
    string? Telefono = null, string? Direccion = null,
    bool Activo = true);