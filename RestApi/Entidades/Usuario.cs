// Entidades/Usuario.cs
namespace RestApi.Entidades;

public class Usuario
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Rol { get; set; } = "";
    public bool Activo { get; set; } = true;
    public string? Telefono { get; set; }
    public string? Direccion { get; set; }
}