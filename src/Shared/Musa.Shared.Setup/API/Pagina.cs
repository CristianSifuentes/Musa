namespace Musa.Shared.Setup.API;

/// <summary>D30: la forma de toda lista paginada en el servidor. <c>Total</c> cuenta lo filtrado, no solo esta página.</summary>
public record Pagina<T>(List<T> Items, int Total, int Page, int PageSize);

/// <summary>Regla R-lista-paginada: page empieza en 1; pageSize, 20 por defecto y 100 como máximo. Fuera de rango, 400.</summary>
public record Paginado(int Page, int PageSize)
{
    public const int PorDefecto = 20, Maximo = 100;

    public int Saltar => (Page - 1) * PageSize;

    public static Paginado De(int? page, int? pageSize) => new(page ?? 1, pageSize ?? PorDefecto);

    public Dictionary<string, string[]> Validar()
    {
        var e = new Dictionary<string, string[]>();
        if (PageSize is < 1 or > Maximo) e["PageSize"] = [$"El tamaño de página va de 1 a {Maximo}."];
        if (Page < 1 || (Page - 1L) * PageSize > int.MaxValue) e["Page"] = ["La página no es válida: empieza en 1."];
        return e;
    }
}
