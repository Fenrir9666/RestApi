// Negocio/AuthServicio.cs
using RestApi.Datos;
using RestApi.Entidades;

namespace RestApi.Negocio;

public class AuthServicio(
    IUsuarioRepositorio repo, TokenServicio tokens, UsuarioServicio usuarios)
{
    public async Task<LoginRespuesta?> LoginAsync(LoginRequest r)
    {
        // 1. El mismo correo normalizado que en el registro
        var correo = (r.Correo ?? "").Trim().ToLower();
        var u = await repo.ObtenerPorCorreoAsync(correo);

        // 2. ¿Existe y la contraseña coincide con su hash?
        if (u is null ||
            !BCrypt.Net.BCrypt.Verify(r.Password ?? "", u.PasswordHash))
            return null;   // → 401, sin decir cuál de los dos falló

        // 3. Todo bien: fabricar el token
        var (token, expira) = tokens.Crear(u);
        return new LoginRespuesta(token, expira, UsuarioServicio.ADto(u));
    }

    public async Task<LoginRespuesta> RegistrarClienteAsync(RegistroClienteRequest r)
    {
        var u = await usuarios.RegistrarClienteEntidadAsync(r);
        var (token, expira) = tokens.Crear(u);
        return new LoginRespuesta(token, expira, UsuarioServicio.ADto(u));
    }
}