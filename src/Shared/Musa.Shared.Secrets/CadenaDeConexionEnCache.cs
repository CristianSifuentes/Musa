namespace Musa.Shared.Secrets;

/// <summary>
/// Guarda la cadena de conexión de un contexto unos minutos (D25 para SQL Server y MySQL, D26 para MongoDB; regla
/// R-cadena-de-conexion-en-cache; escenario C1). Vive en Secrets porque la usan Setup y Shared.Databases.MongoDb. Antes, cada DbContext —uno
/// por petición y por mensaje— pedía la dirección a Consul y la contraseña a Vault por HTTP, con un VaultClient nuevo cada
/// vez: con 1000 pedidos y 25 hilos a la vez, algunas de esas llamadas se cortaban («response ended prematurely») y la
/// petición o el mensaje fallaban sin que la base tuviera nada que ver. La caducidad deja que una contraseña rotada en
/// Vault se recoja sola; un fallo no se guarda, así que la siguiente petición vuelve a intentarlo.
/// </summary>
public sealed class CadenaDeConexionEnCache
{
    public static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(5);

    private readonly SemaphoreSlim _cerrojo = new(1, 1);
    private readonly TimeProvider _reloj;
    private string? _cadena;
    private DateTimeOffset _caduca;

    public CadenaDeConexionEnCache(TimeProvider? reloj = null) => _reloj = reloj ?? TimeProvider.System;

    public async Task<string> Obtener(Func<Task<string>> resolver)
    {
        if (_cadena is { } vigente && _reloj.GetUtcNow() < _caduca) return vigente;
        await _cerrojo.WaitAsync();
        try
        {
            if (_cadena is { } otra && _reloj.GetUtcNow() < _caduca) return otra;   // otro hilo ya la resolvió
            string nueva = await resolver();
            (_cadena, _caduca) = (nueva, _reloj.GetUtcNow() + Vigencia);
            return nueva;
        }
        finally { _cerrojo.Release(); }
    }
}
