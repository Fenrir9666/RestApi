using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using QRCoder;
using RestApi.Datos;
using RestApi.Entidades;
using RestApi.Negocio;
using RestApi.Web;
using System.Text;

var builder = WebApplication.CreateBuilder(args);
var cn = builder.Configuration.GetConnectionString("Restaurante");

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

// Configuración JWT
var jwt = builder.Configuration.GetSection("Jwt");

// Servicio de autenticación
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["Key"]!)),
            NameClaimType = "name",
            RoleClaimType = "role"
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

// Configuración CORS para Angular
builder.Services.AddCors(o =>
    o.AddPolicy("Angular", p => p
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var app = builder.Build();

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
