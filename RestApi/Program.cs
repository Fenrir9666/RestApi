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

// Base de Datos (Usa UseMySql si tu profe usa MySQL, o UseSqlServer si usas SQL LocalDB)
builder.Services.AddDbContext<RestauranteContext>(
    o => o.UseSqlServer(cn));

// Creamos el builder para JWT
var jwt = builder.Configuration.GetSection("Jwt");

// Creamos servicio de autenticación y autorización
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

// Definición de la política que le faltaba a tu app anterior
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("SoloAdmin",
        p => p.RequireRole(Roles.Administrador));

var app = builder.Build();

// Configurar acceso (El orden importa)
app.UseAuthentication();
app.UseAuthorization();

// Mapeamos los endpoints
app.MapPlatoEndpoints();
app.MapCategoriaEndpoints();
app.MapMesaEndpoints();
app.MapUsuarioEndpoints();
app.MapAuthEndpoints();

app.Run();