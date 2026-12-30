using System.Security.Cryptography;
using System.Text;

namespace Musa.API.Public;

/// <summary>
/// El código que se da a cada invitado (D35, R-codigo-de-acceso). Lo que llega de fuera no ve nada sin él. Si no hay código
/// configurado, la puerta exterior está cerrada: olvidarlo no la abre. No es un login: no dice quién entró.
/// </summary>
public class CodigoDeAcceso(string? codigo)
{
    public const string Cookie = "musa_acceso", Ruta = "/entrar";
    public const int LargoMinimo = 16;   // aleatorio y largo: adivinarlo probando no es viable
    private readonly string _codigo = codigo?.Trim() ?? "";

    public bool Configurado => _codigo.Length >= LargoMinimo;

    public bool EsCorrecto(string? intento) => Configurado && Iguales(intento?.Trim(), _codigo);

    /// <summary>Lo que se guarda en el navegador: una huella, no el código. Cambiar el código echa a todos.</summary>
    public string Pase => Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(_codigo), "musa-pase-v1"u8));

    public bool PaseValido(string? pase) => Configurado && Iguales(pase, Pase);

    private static bool Iguales(string? a, string b) =>   // en tiempo constante, y sobre huellas: no revela ni el largo
        a is not null && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(a)), SHA256.HashData(Encoding.UTF8.GetBytes(b)));

    /// <summary>Atiende a quien aún no tiene pase: le enseña el formulario o comprueba su código. Nada más.</summary>
    public async Task Pedir(HttpContext c)
    {
        c.Response.Headers.CacheControl = "no-store";
        c.Response.Headers.ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'; frame-ancestors 'none'";
        if (!Configurado) { c.Response.StatusCode = 403; await c.Response.WriteAsync("La demostración está cerrada."); return; }

        bool entra = HttpMethods.IsPost(c.Request.Method) && c.Request.Path.Equals(Ruta, StringComparison.OrdinalIgnoreCase);
        if (entra && c.Request.HasFormContentType && c.Request.ContentLength is <= 1024)
        {
            if (EsCorrecto((await c.Request.ReadFormAsync())["codigo"]))
            {
                c.Response.Cookies.Append(Cookie, Pase, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromHours(12) });
                c.Response.Redirect("/"); return;
            }
            await Task.Delay(500);
        }
        c.Response.StatusCode = 401;
        if (c.Request.Path.StartsWithSegments("/api") || c.Request.Path.StartsWithSegments("/health")) return;   // a la web le basta el 401
        c.Response.ContentType = "text/html; charset=utf-8";
        await c.Response.WriteAsync(Pagina(entra));
    }

    private static string Pagina(bool fallo) => $$"""
        <!doctype html><html lang="es-MX"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
        <meta name="robots" content="noindex"><title>Entrar · Musa</title><style>
        :root{color-scheme:light dark}body{margin:0;min-height:100vh;display:grid;place-items:center;font:16px/1.5 system-ui,sans-serif;background:light-dark(#f4f6f5,#101514);color:light-dark(#17211e,#e8eeec)}
        form{display:grid;gap:.75rem;width:min(22rem,calc(100vw - 2rem))}h1{margin:0;font-size:1.5rem}p{margin:0}label{font-weight:600}
        input,button{font:inherit;min-height:2.75rem;padding:0 .8rem;border-radius:6px;border:1px solid light-dark(#7b8884,#75857f)}
        button{background:light-dark(#0b6350,#6fd3b7);color:light-dark(#fff,#06231c);border:0;cursor:pointer}.error{color:light-dark(#a4262c,#ff9f9a)}</style></head>
        <body><main><form method="post" action="/entrar"><h1>Musa</h1><p>Demostración con datos ficticios.</p>
        <label for="codigo">Código de acceso</label><input id="codigo" name="codigo" type="password" autocomplete="off" required autofocus>
        {{(fallo ? "<p class=\"error\" role=\"alert\">El código no es correcto.</p>" : "")}}<button>Entrar</button></form></main></body></html>
        """;
}
