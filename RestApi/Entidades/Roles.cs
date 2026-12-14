// Entidades/Roles.cs
namespace RestApi.Entidades;

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Mesero = "Mesero";
    public const string Cocina = "Cocina";
    public const string Cliente = "Cliente";

    public static readonly string[] Internos =
        [Administrador, Mesero, Cocina];

    public static readonly string[] Todos =
        [Administrador, Mesero, Cocina, Cliente];
}