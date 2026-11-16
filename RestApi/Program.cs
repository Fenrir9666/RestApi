using RestApi.Datos;
using RestApi.Negocio;
using RestApi.Web;
using Microsoft.EntityFrameworkCore;
using QRCoder;

var builder = WebApplication.CreateBuilder(args);

// Obtenemos la cadena de conexión desde appsettings.json
var cn = builder.Configuration
    .GetConnectionString("Restaurante");

// =========================================================================
// 1. REGISTRO DE SERVICIOS (INYECCIÓN DE DEPENDENCIAS)
// =========================================================================

// Configuración general de BASE DE DATOS (Entity Framework Core)
builder.Services.AddDbContext<RestauranteContext>(
    o => o.UseSqlServer(cn));

// Servicios de PRODUCTOS
builder.Services.AddScoped<ProductoRepositorio>();
builder.Services.AddScoped<ProductoServicio>();

// Servicios de PLATOS
builder.Services.AddScoped<IPlatoRepositorio, PlatoRepositorio>();
builder.Services.AddScoped<PlatoServicio>();

// Servicios de CATEGORÍAS
builder.Services.AddScoped<ICategoriaRepositorio, CategoriaRepositorio>();
builder.Services.AddScoped<CategoriaServicio>();

// Servicios de MESAS (Listo para cuando agregues su repositorio y servicio)
builder.Services.AddScoped<IMesaRepositorio, MesaRepositorio>();
builder.Services.AddScoped<MesaServicio>();

// Servicios de USUARIOS
builder.Services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
builder.Services.AddScoped<UsuarioServicio>();

// CREACIÓN DE LA APLICACIÓN
var app = builder.Build();

// =========================================================================
// 2. MAPEO DE ENDPOINTS
// =========================================================================

// Mapeamos los endpoints de platos organizados en su propia clase
app.MapPlatoEndpoints();

// Mapeamos los endpoints de categorías organizados en su propia clase
app.MapCategoriaEndpoints();

// Mapeamos los endpoints de mesas (Descomentar cuando crees MesaEndpoints)
app.MapMesaEndpoints();

// Mapeamos los endpoints de usuarios organizados en su propia clase
app.MapUsuarioEndpoints();

// (Opcional si mantienes productos de prueba sueltos, o puedes moverlos también)
app.MapGet("/productos", (ProductoServicio servicio) =>
{
    var productosDisponibles = servicio.ListarDisponibles();
    return Results.Ok(productosDisponibles);
});

app.Run();
