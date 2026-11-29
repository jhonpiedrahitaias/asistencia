using Asistencia.Api.Endpoints;
using Asistencia.Api.Errores;
using Asistencia.Api.Seguridad;
using Asistencia.Application.Solicitudes;
using Asistencia.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Una solicitud válida pesa menos de 2 KB: no se aceptan cuerpos grandes.
builder.WebHost.ConfigureKestrel(opciones => opciones.Limits.MaxRequestBodySize = 16 * 1024);

// Núcleo: casos de uso.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<RegistrarSolicitud>();
builder.Services.AddScoped<ConsultarSolicitudes>();

// Adaptador de salida: base de datos.
builder.Services.AddInfraestructura(proveedor =>
    proveedor.GetRequiredService<IConfiguration>().GetConnectionString("Asistencia")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'Asistencia'."));

// Adaptador de entrada: HTTP. Toda ruta exige un usuario autenticado.
builder.Services.Configure<OpcionesAutenticacion>(builder.Configuration.GetSection("Autenticacion"));
builder.Services.AddAuthentication(TokenFijoHandler.Esquema)
    .AddScheme<AuthenticationSchemeOptions, TokenFijoHandler>(TokenFijoHandler.Esquema, null);
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy(Politicas.Registrar, politica => politica.RequireRole(Roles.AgenteAerolinea));
builder.Services.AddExceptionHandler<ManejadorExcepciones>();

// La lista del chárter viaja comprimida. También en HTTPS: la sesión va en un encabezado, no en cookies.
builder.Services.AddResponseCompression(opciones => opciones.EnableForHttps = true);

var app = builder.Build();

app.UseResponseCompression();
app.UseExceptionHandler(_ => { });
app.Use((contexto, siguiente) =>
{
    // Respuestas con datos personales: el navegador no debe guardarlas en la tableta.
    contexto.Response.Headers.CacheControl = "no-store";
    return siguiente(contexto);
});
app.UseAuthentication();
app.UseAuthorization();
app.MapSolicitudes();

// "dotnet run -- sembrar" borra la base local, la vuelve a sembrar con la hora actual y termina.
// La base solo se prepara (o se borra) en desarrollo.
var reiniciar = args.Contains("sembrar");
if (app.Environment.IsDevelopment())
{
    await app.Services.PrepararBaseDeDatosAsync(
        reiniciar, app.Configuration.GetValue("Semilla:SolicitudesAN8120", 0));
}

if (reiniciar)
{
    return;
}

app.Run();