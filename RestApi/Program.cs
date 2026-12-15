using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QRCoder;
using RestApi.Datos;
using RestApi.Entidades;
using RestApi.Negocio;
using RestApi.Web;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var cn = builder.Configuration.GetConnectionString("Restaurante");
var jwt = builder.Configuration.GetSection("Jwt");
var jwtIssuer = jwt["Issuer"];
var jwtAudience = jwt["Audience"];
var jwtKey = jwt["Key"];
var jwtExpirationMinutes = jwt.GetValue<int?>("MinutosExpiracion");

if (string.IsNullOrWhiteSpace(cn))
{
    throw new InvalidOperationException(
        "Falta ConnectionStrings:Restaurante. Configúrala mediante User Secrets en desarrollo o una variable de entorno en producción.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience) ||
    string.IsNullOrWhiteSpace(jwtKey) ||
    Encoding.UTF8.GetByteCount(jwtKey) < 32 ||
    jwtExpirationMinutes is null or <= 0)
{
    throw new InvalidOperationException(
        "La configuración Jwt está incompleta o es inválida. Define Issuer, Audience, una Key de al menos 32 bytes y MinutosExpiracion positivo.");
}

// Plato Servicio
builder.Services.AddScoped<IPlatoRepositorio, PlatoRepositorio>();
builder.Services.AddScoped<PlatoServicio>();

// Categoria Servicio
builder.Services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
builder.Services.AddScoped<CategoriaServicio>();

// Mesa Servicio
builder.Services.AddScoped<IMesaRepositorio, MesaRepositorio>();
builder.Services.AddScoped<MesaServicio>();

// Usuario Servicio
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<UsuarioServicio>();

// JWT - Login
builder.Services.AddScoped<TokenServicio>();
builder.Services.AddScoped<AuthServicio>();

// Reporte Servicio
builder.Services.AddScoped<IReporteRepositorio, ReporteRepositorio>();
builder.Services.AddScoped<ReporteServicio>();

// Pedido Servicio
builder.Services.AddScoped<IPedidoRepositorio, PedidoRepositorio>();
builder.Services.AddScoped<PedidoServicio>();

// Base de Datos
builder.Services.AddDbContext<RestauranteContext>(o =>
{
    o.UseSqlServer(cn);
    o.LogTo(Console.WriteLine, LogLevel.Information);
});

// Servicio de autenticación
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,
            ValidateAudience = true,
            ValidAudience = jwtAudience,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = async ctx =>
            {
                var claimSub = ctx.Principal?.FindFirstValue("sub")
                    ?? ctx.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                if (!int.TryParse(claimSub, out var userId))
                {
                    ctx.Fail("Token sin identificador de usuario válido.");
                    return;
                }

                var repo = ctx.HttpContext.RequestServices.GetRequiredService<IUsuarioRepositorio>();
                if (!await repo.EstaActivoAsync(userId))
                {
                    ctx.Fail("La cuenta de usuario no existe o está inactiva.");
                }
            }
        };
    });

// Políticas de autorización por roles
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SoloAdmin",
        p => p.RequireRole(Roles.Administrador))
    .AddPolicy("Personal",
        p => p.RequireRole(Roles.Administrador,
                           Roles.Mesero, Roles.Cocina))
    .AddPolicy("Mesero",
        p => p.RequireRole(Roles.Mesero))
    .AddPolicy("Cocina",
        p => p.RequireRole(Roles.Cocina))
    .AddPolicy("Cliente",
        p => p.RequireRole(Roles.Cliente))
    .AddPolicy("PersonalOCliente",
        p => p.RequireRole(Roles.Administrador,
                           Roles.Mesero, Roles.Cocina, Roles.Cliente));

// Configuración CORS para Angular (configurable por appsettings / variables de entorno)
var origenesCors = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .Where(url => !string.IsNullOrWhiteSpace(url))
    .Select(url => url.Trim().TrimEnd('/'))
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .ToArray();

if (origenesCors.Length == 0)
{
    origenesCors = ["http://localhost:4200", "https://itqrestaurante.netlify.app"];
}

builder.Services.AddCors(o =>
    o.AddPolicy("Angular", p => p
        .WithOrigins(origenesCors)
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

Respuestas.EsDesarrollo = app.Environment.IsDevelopment();

// Manejador global para excepciones fuera de Respuestas.Manejar (p. ej. JSON malformado)
app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var ex = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        var result = ex is BadHttpRequestException badReq
            ? Results.BadRequest(new { error = badReq.Message })
            : Respuestas.ErrorInterno(ex);

        await result.ExecuteAsync(context);
    });
});

// Orden de middlewares (CORS -> Auth -> Autorización -> Endpoints)
app.UseCors("Angular");
app.UseAuthentication();
app.UseAuthorization();

// Mapeo de endpoints
app.MapPlatoEndpoints();
app.MapCategoriaEndpoints();
app.MapMesaEndpoints();
app.MapUsuarioEndpoints();
app.MapAuthEndpoints();
app.MapReporteEndpoints();
app.MapPedidoEndpoints();

app.Run();
