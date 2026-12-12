using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Parqueo.Repositorio.Servicios;

namespace Parqueo.Mvc.Seguridad;

/// <summary>Sección "Autenticacion" de appsettings.json.</summary>
public class OpcionesAutenticacion
{
    public const string Seccion = "Autenticacion";

    public OpcionesGitHub GitHub { get; set; } = new();

    /// <summary>Usuarios de GitHub que reciben el rol Administrador la primera vez que ingresan.</summary>
    public string[] AdministradoresIniciales { get; set; } = Array.Empty<string>();

    /// <summary>Solo en Development: muestra botones para entrar como ReadOnly, Cajero o Administrador sin GitHub.</summary>
    public bool PermitirIngresoDePrueba { get; set; }

    public bool GitHubConfigurado =>
        !string.IsNullOrWhiteSpace(GitHub.ClientId) && !string.IsNullOrWhiteSpace(GitHub.ClientSecret);
}

public class OpcionesGitHub
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
}

public static class AutenticacionGitHub
{
    public const string Esquema = "GitHub";

    /// <summary>
    /// Registra el inicio de sesión con GitHub (OAuth 2.0) usando el manejador OAuth que trae ASP.NET Core.
    /// Al volver de GitHub se crea o actualiza el usuario en PRQ_Usuarios con el perfil ReadOnly por defecto.
    /// </summary>
    public static AuthenticationBuilder AddGitHub(this AuthenticationBuilder builder, OpcionesAutenticacion opciones)
    {
        return builder.AddOAuth(Esquema, "GitHub", o =>
        {
            o.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
            o.ClientId = opciones.GitHub.ClientId;
            o.ClientSecret = opciones.GitHub.ClientSecret;
            o.CallbackPath = "/signin-github";   // debe coincidir con la "Authorization callback URL" registrada en GitHub

            o.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
            o.TokenEndpoint = "https://github.com/login/oauth/access_token";
            o.UserInformationEndpoint = "https://api.github.com/user";
            o.Scope.Add("read:user");
            o.Scope.Add("user:email");

            o.ClaimActions.MapJsonKey(ClaimTypes.NameIdentifier, "id");
            o.ClaimActions.MapJsonKey(ClaimTypes.Name, "login");
            o.ClaimActions.MapJsonKey("urn:github:name", "name");
            o.ClaimActions.MapJsonKey(ClaimTypes.Email, "email");

            o.Events.OnCreatingTicket = async contexto =>
            {
                // 1. Pedir a GitHub los datos del usuario con el token recibido
                using var solicitud = new HttpRequestMessage(HttpMethod.Get, contexto.Options.UserInformationEndpoint);
                solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", contexto.AccessToken);
                solicitud.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                solicitud.Headers.UserAgent.Add(new ProductInfoHeaderValue("ParqueoMvc", "1.0"));

                using var respuesta = await contexto.Backchannel.SendAsync(solicitud, contexto.HttpContext.RequestAborted);
                respuesta.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
                contexto.RunClaimActions(json.RootElement);

                // 2. Sign in / sign up en nuestras tablas (PRQ_Usuarios, PRQ_UsuarioRoles)
                var seguridad = contexto.HttpContext.RequestServices.GetRequiredService<ServicioSeguridad>();
                var identidad = contexto.Identity!;
                var usuario = await seguridad.RegistrarIngresoExternoAsync(
                    Esquema,
                    identidad.FindFirst(ClaimTypes.NameIdentifier)!.Value,
                    identidad.FindFirst(ClaimTypes.Name)?.Value ?? "",
                    identidad.FindFirst("urn:github:name")?.Value ?? "",
                    identidad.FindFirst(ClaimTypes.Email)?.Value,
                    opciones.AdministradoresIniciales);

                identidad.AddClaim(new Claim(ClaimsParqueo.IdUsuario, usuario.Id.ToString()));
                identidad.AddClaim(new Claim(ClaimsParqueo.Proveedor, Esquema));
            };
        });
    }
}
