using System.Text.Json.Serialization;
using Parqueo.Repositorio.TiempoReal;
using Parqueo.Repositorio;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Repositorio compartido (decide BD o JSON según appsettings.json -> "Repositorio")
builder.Services.AddRepositorioParqueo(builder.Configuration, builder.Environment);

// SignalR
builder.Services.AddSignalR();
builder.Services.AddScoped<NotificadorParqueo>();

// CORS: la página del MVC (otro puerto) se conecta al hub del API
var origenes = builder.Configuration.GetSection("OrigenesPermitidos").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(o => o.AddPolicy("Mvc", p => p
    .WithOrigins(origenes)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

#if !VERIFICACION_LOCAL
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
#endif

var app = builder.Build();

// Crea la base SQLite (Datos/parqueo.db) con datos de prueba si no existe
await app.Services.InicializarBaseDatosParqueoAsync();

#if !VERIFICACION_LOCAL
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
#endif

app.UseCors("Mvc");
app.UseAuthorization();

app.MapControllers();
app.MapHub<ParqueoHub>(ParqueoHub.Ruta);

app.Run();
