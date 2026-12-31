using System.Text.Json;

namespace Musa.API.Public.Tienda;

/// <summary>Un servicio de Musa no respondió, o respondió algo que no se puede usar.</summary>
public sealed class ServicioCaido(string servicio, Exception? causa = null) : Exception($"{servicio} no respondió", causa);

/// <summary>Las llamadas de la tienda a los demás servicios, por su nombre en el descubrimiento.</summary>
public class ServiciosDeMusa(IHttpClientFactory http, IServiceDiscovery discovery)
{
    public const string Cliente = "tienda";
    private static readonly TimeSpan Tope = TimeSpan.FromSeconds(5);

    public async Task<T> Leer<T>(string servicio, string ruta, CancellationToken ct)
    {
        using var tope = CancellationTokenSource.CreateLinkedTokenSource(ct);
        tope.CancelAfter(Tope);
        try
        {
            string direccion = await discovery.GetFullAddress(servicio, tope.Token);
            return await http.CreateClient(Cliente).GetFromJsonAsync<T>($"{direccion}{ruta}", tope.Token) ?? throw new ServicioCaido(servicio);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
            ex is HttpRequestException or OperationCanceledException or JsonException or ArgumentException)   // Argument: no está en Consul
        {
            throw new ServicioCaido(servicio, ex);
        }
    }

    /// <summary>
    /// Envía y devuelve el estado con su cuerpo; un 5xx es un servicio caído. El cliente HTTP de Musa repite solo los fallos
    /// pasajeros: aquí no compra dos veces, porque todo lo que se envía se puede repetir (correo único, clave de idempotencia).
    /// </summary>
    public async Task<(int Estado, JsonElement Cuerpo)> Enviar(string servicio, string ruta, object cuerpo, string? clave, CancellationToken ct)
    {
        try
        {
            string direccion = await discovery.GetFullAddress(servicio, ct);
            using var peticion = new HttpRequestMessage(HttpMethod.Post, $"{direccion}{ruta}") { Content = JsonContent.Create(cuerpo) };
            if (clave is not null) peticion.Headers.Add("Idempotency-Key", clave);
            using HttpResponseMessage r = await http.CreateClient(Cliente).SendAsync(peticion, ct);
            if ((int)r.StatusCode >= 500) throw new ServicioCaido(servicio);
            return ((int)r.StatusCode, await r.Content.ReadFromJsonAsync<JsonElement>(ct));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or ArgumentException)
        {
            throw new ServicioCaido(servicio, ex);
        }
    }

    /// <summary>Lee, o null si responde 404.</summary>
    public async Task<T?> LeerSiExiste<T>(string servicio, string ruta, CancellationToken ct) where T : class
    {
        try { return await Leer<T>(servicio, ruta, ct); }
        catch (ServicioCaido ex) when (ex.InnerException is HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound }) { return null; }
    }
}

/// <summary>
/// /api/shop (D37): lo único de Musa que ve un comprador. Aquí no hay nada del panel; quién puede llegar lo decide
/// <see cref="PuertaExterior"/>.
/// </summary>
public static class TiendaEndpoints
{
    public const string Base = "/api/shop";

    public static void AddTienda(this IServiceCollection servicios, IConfiguration configuracion)
    {
        string[] Lista(string clave) => configuracion.GetSection(clave).Get<string[]>() ?? [];   // sin lista, no se vende nada
        servicios.AddSingleton(new Coleccion(Lista("Shop:Collection"), Lista("Shop:Countries")));
        servicios.AddHttpClient(ServiciosDeMusa.Cliente);
        servicios.AddScoped<ServiciosDeMusa>();
        servicios.AddSingleton(new Seguimiento(configuracion["Shop:TrackingKey"]));
        servicios.AddScoped(s => new Compras(s.GetRequiredService<Coleccion>(), s.GetRequiredService<ServiciosDeMusa>(), s.GetRequiredService<Seguimiento>(),
            configuracion.GetValue("Shop:CustomerTypeId", 1), s.GetRequiredService<ILogger<Compras>>()));
    }

    public static void MapTienda(this WebApplication app)
    {
        RouteGroupBuilder tienda = app.MapGroup(Base).AddEndpointFilter(async (contexto, siguiente) =>
        {
            try { return await siguiente(contexto); }
            catch (ServicioCaido ex)
            {
                contexto.HttpContext.RequestServices.GetRequiredService<ILogger<ServiciosDeMusa>>().LogWarning(ex, "La tienda no pudo responder");
                return Results.Problem(statusCode: 503, title: "La tienda no responde en este momento. Inténtalo de nuevo en unos segundos.");
            }
        });

        tienda.MapGet("/products", async (Coleccion coleccion, ServiciosDeMusa musa, CancellationToken ct) => Results.Ok(await Piezas(coleccion, musa, ct)));

        tienda.MapGet("/products/{code}", async (string code, Coleccion coleccion, ServiciosDeMusa musa, CancellationToken ct) =>
            coleccion.Contiene(code) && (await Piezas(coleccion, musa, ct)).Find(p => p.Code.Equals(code, StringComparison.OrdinalIgnoreCase)) is { } pieza
                ? Results.Ok(pieza)
                : Results.Problem(statusCode: 404, title: "Esa pieza no está en la tienda."));

        tienda.MapGet("/countries", async (Coleccion coleccion, ServiciosDeMusa musa, CancellationToken ct) => Results.Ok(
            coleccion.Envios(await musa.Leer<List<PaisDeOrganizacion>>(DiscoveryServices.Microservices.Customers, "/api/organization/countries", ct))));

        tienda.MapPost("/orders", ([Microsoft.AspNetCore.Mvc.FromHeader(Name = "Idempotency-Key")] string? clave, Compra compra, Compras compras,
            CancellationToken ct) => compras.Comprar(clave, compra, ct));

        tienda.MapGet("/orders/{id:int}/{firma}", (int id, string firma, Compras compras, CancellationToken ct) => compras.Seguir(id, firma, ct));
    }

    private static async Task<List<Pieza>> Piezas(Coleccion coleccion, ServiciosDeMusa musa, CancellationToken ct)
    {
        var productos = musa.Leer<List<ProductoDeCatalogo>>(DiscoveryServices.Microservices.Catalog, "/api/catalog/products", ct);
        var categorias = musa.Leer<List<CategoriaDeCatalogo>>(DiscoveryServices.Microservices.Catalog, "/api/catalog/categories", ct);
        await Task.WhenAll(productos, categorias);
        return coleccion.Elegir(await productos, await categorias);
    }
}
