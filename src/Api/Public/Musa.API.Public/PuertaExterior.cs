using Microsoft.Extensions.FileProviders;

namespace Musa.API.Public;

/// <summary>
/// La puerta exterior (D34, R-puerta-exterior): lo que llega de fuera de la Mac, por Tailscale, solo puede ver la web y las APIs que
/// la web usa. Es una lista de lo PERMITIDO: una ruta nueva nace cerrada. En local no cambia nada.
/// </summary>
public static class PuertaExterior
{
    private static readonly PathString[] Apis =
        ["/api/catalog/products", "/api/catalog/categories", "/api/customers", "/api/organization", "/api/sales/orders"];

    /// <summary>¿Viene de fuera? Todo lo que no se pida como localhost, o que un intermediario haya reenviado.</summary>
    public static bool EsExterior(string? host, bool reenviada) =>
        reenviada || host?.Trim('[', ']').ToLowerInvariant() is not ("localhost" or "127.0.0.1" or "::1");

    /// <summary>¿Puede llegar a un servicio desde fuera?</summary>
    public static bool ApiAbierta(PathString ruta) =>
        ruta.Equals("/health", StringComparison.OrdinalIgnoreCase) || Apis.Any(a => ruta.StartsWithSegments(a));

    /// <summary>
    /// Desde fuera, sin el código no se ve nada (D35). Con él, una API abierta sigue su camino y todo lo demás termina aquí: un
    /// archivo de la web, su página de inicio o 404. Nada de lo demás llega a Swagger, a los paneles ni a las rutas antiguas.
    /// </summary>
    public static void UsarPuertaExterior(this WebApplication app, IFileProvider? web, CodigoDeAcceso acceso)
    {
        static bool Fuera(HttpContext c) => EsExterior(c.Request.Host.Host,
            c.Request.Headers.ContainsKey("X-Forwarded-For") || c.Request.Headers.ContainsKey("X-Forwarded-Host"));
        app.MapWhen(c => Fuera(c) && !acceso.PaseValido(c.Request.Cookies[CodigoDeAcceso.Cookie]), sinPase => sinPase.Run(acceso.Pedir));
        app.MapWhen(c => Fuera(c) && !ApiAbierta(c.Request.Path), fuera => fuera.Run(c => MusaWeb.Responder(c, web)));
    }
}

/// <summary>Musa Web compilada, servida por el gateway: un solo origen para la web y la API, sin CORS.</summary>
public static class MusaWeb
{
    /// <summary>Los archivos de la web, o null si no está configurada o no se ha compilado.</summary>
    public static IFileProvider? Archivos(IConfiguration configuracion) =>
        configuracion["Web:Root"] is { Length: > 0 } carpeta && File.Exists(Path.Combine(carpeta, "index.html"))
            ? new PhysicalFileProvider(Path.GetFullPath(carpeta)) : null;

    public static async Task Responder(HttpContext c, IFileProvider? web)
    {
        string ruta = c.Request.Path.Value ?? "/";
        bool leer = HttpMethods.IsGet(c.Request.Method) || HttpMethods.IsHead(c.Request.Method);
        if (web is null || !leer || c.Request.Path.StartsWithSegments("/api")) { c.Response.StatusCode = 404; return; }

        IFileInfo archivo = web.GetFileInfo(ruta);   // PhysicalFileProvider no sale de su carpeta ni sirve archivos ocultos
        bool existe = archivo.Exists && !archivo.IsDirectory;
        if (!existe && Path.HasExtension(ruta)) { c.Response.StatusCode = 404; return; }   // un script que falta no es la página
        if (!existe) archivo = web.GetFileInfo("/index.html");   // las rutas de la web las resuelve Angular

        bool esPagina = archivo.Name.Equals("index.html", StringComparison.OrdinalIgnoreCase);
        c.Response.ContentType = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider()
            .TryGetContentType(archivo.Name, out string? tipo) ? tipo : "application/octet-stream";
        c.Response.ContentLength = archivo.Length;
        // Los archivos compilados llevan su huella en el nombre; la página, no: si se guardara, seguiría pidiendo los viejos.
        c.Response.Headers.CacheControl = esPagina || !archivo.Name.Contains('-') ? "no-cache" : "public, max-age=31536000, immutable";
        c.Response.Headers.XContentTypeOptions = "nosniff";
        c.Response.Headers["Referrer-Policy"] = "same-origin";
        c.Response.Headers.ContentSecurityPolicy = "frame-ancestors 'none'";
        if (HttpMethods.IsGet(c.Request.Method)) await c.Response.SendFileAsync(archivo);
    }
}
