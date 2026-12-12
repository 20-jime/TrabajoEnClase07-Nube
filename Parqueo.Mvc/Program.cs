using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Parqueo.Mvc.Seguridad;
using Parqueo.Repositorio;
using Parqueo.Repositorio.TiempoReal;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(o =>
    // Todos los formularios POST deben traer el token antifalsificación
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Mismo repositorio que usa el API (BD o JSON según appsettings.json -> "Repositorio")
builder.Services.AddRepositorioParqueo(builder.Configuration, builder.Environment);

// SignalR: en la nube la página de gráficas se conecta al hub de esta misma aplicación,
// y la caja avisa cada vez que registra una entrada o una salida.
builder.Services.AddSignalR();
builder.Services.AddScoped<NotificadorParqueo>();

// Azure App Service atiende HTTPS y reenvía la solicitud por HTTP a la aplicación.
// Con esto la aplicación sabe que el usuario entró por HTTPS (necesario para el callback de GitHub).
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

// ---------------- Autenticación ----------------
var opcionesAuth = builder.Configuration.GetSection(OpcionesAutenticacion.Seccion).Get<OpcionesAutenticacion>() ?? new();
builder.Services.Configure<OpcionesAutenticacion>(builder.Configuration.GetSection(OpcionesAutenticacion.Seccion));

var autenticacion = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Cuenta/IniciarSesion";
        o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
        o.LogoutPath = "/Cuenta/CerrarSesion";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
    });

if (opcionesAuth.GitHubConfigurado)
    autenticacion.AddGitHub(opcionesAuth);

// ---------------- Autorización por permisos (PRQ_RolPermisos) ----------------
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermisoPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermisoHandler>();
builder.Services.AddScoped<IClaimsTransformation, TransformadorClaims>();

var app = builder.Build();

// Crea la base SQLite (Datos/parqueo.db) con datos de prueba si no existe
await app.Services.InicializarBaseDatosParqueoAsync();

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<ParqueoHub>(ParqueoHub.Ruta);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Graficas}/{action=Index}/{id?}");

app.Run();
