using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Asistencia.Api.Errores;
using Asistencia.Application.Comun;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Asistencia.Api.Seguridad;

public static class Roles
{
    public const string AgenteAerolinea = "AGENTE_AEROLINEA";
    public const string Coordinador = "COORDINADOR";
}

public static class Politicas
{
    public const string Registrar = "RegistrarSolicitudes";
}

public sealed class OpcionesAutenticacion
{
    public List<UsuarioConfigurado> Usuarios { get; set; } = [];
}

public sealed class UsuarioConfigurado
{
    public string Token { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    public string? Aerolinea { get; set; }
}

/// <summary>
/// Autenticación simulada: "Authorization: Bearer &lt;token&gt;" contra los usuarios de la configuración.
/// Se reemplaza por un proveedor real (JWT) sin tocar los casos de uso.
/// </summary>
public sealed class TokenFijoHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> opciones,
    ILoggerFactory registros,
    UrlEncoder codificador,
    IOptions<OpcionesAutenticacion> autenticacion)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, registros, codificador)
{
    public const string Esquema = "TokenFijo";
    public const string ClaimAerolinea = "aerolinea";
    private const string Prefijo = "Bearer ";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var encabezado = Request.Headers.Authorization.ToString();
        if (!encabezado.StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var recibido = Encoding.UTF8.GetBytes(encabezado[Prefijo.Length..].Trim());

        // Comparación en tiempo constante: el tiempo de respuesta no revela cuánto acertó el token.
        var usuario = autenticacion.Value.Usuarios.FirstOrDefault(u =>
            u.Token.Length > 0
            && CryptographicOperations.FixedTimeEquals(recibido, Encoding.UTF8.GetBytes(u.Token)));

        if (usuario is null)
        {
            return Task.FromResult(AuthenticateResult.Fail("Token no válido."));
        }

        List<Claim> claims = [new(ClaimTypes.Name, usuario.Nombre), new(ClaimTypes.Role, usuario.Rol)];
        if (!string.IsNullOrEmpty(usuario.Aerolinea))
        {
            claims.Add(new(ClaimAerolinea, usuario.Aerolinea));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema));

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Esquema)));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties propiedades) =>
        RespuestasError.EscribirAsync(
            Context, StatusCodes.Status401Unauthorized, "NO_AUTENTICADO", "Falta un token válido.");

    protected override Task HandleForbiddenAsync(AuthenticationProperties propiedades) =>
        RespuestasError.EscribirAsync(
            Context, StatusCodes.Status403Forbidden, "SIN_PERMISO", "No tienes permiso para esta operación.");
}

public static class UsuarioActual
{
    // La aerolínea solo se entrega al rol de agente: un rol desconocido no puede operar ningún vuelo.
    public static Usuario AUsuario(this ClaimsPrincipal principal) => new(
        principal.Identity?.Name ?? string.Empty,
        principal.IsInRole(Roles.Coordinador) ? Rol.Coordinador : Rol.AgenteAerolinea,
        principal.IsInRole(Roles.AgenteAerolinea)
            ? principal.FindFirstValue(TokenFijoHandler.ClaimAerolinea)
            : null);
}