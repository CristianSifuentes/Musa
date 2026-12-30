using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Scattered.Shared.Communication.Consumer.Inbox;

namespace Scattered.Shared.Setup.Services;

/// <summary>
/// El inbox de un contexto de Musa en SU base de SQL Server (D6, paso 6.1): tabla dbo.Inbox (Consumer, MessageIdentifier).
/// Misma semántica que MongoInbox (paso 3.3): primero el efecto, después la marca; una reentrega se reconoce y se ignora.
/// TDb es el DbContext del contexto: el inbox vive con sus datos y con su usuario.
/// </summary>
public sealed class SqlServerInbox<TDb>(IServiceScopeFactory scopes) : IInbox where TDb : DbContext
{
    public async Task<bool> AlreadyProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        TDb db = scope.ServiceProvider.GetRequiredService<TDb>();
        return await db.Database.SqlQuery<int>(
                $"SELECT COUNT(*) AS Value FROM dbo.Inbox WHERE Consumer = {consumer} AND MessageIdentifier = {messageIdentifier}")
            .SingleAsync(cancellationToken) > 0;
    }

    public async Task MarkProcessed(string consumer, string messageIdentifier, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = scopes.CreateScope();
        TDb db = scope.ServiceProvider.GetRequiredService<TDb>();
        await db.Database.ExecuteSqlAsync(
            $"""
             IF NOT EXISTS (SELECT 1 FROM dbo.Inbox WHERE Consumer = {consumer} AND MessageIdentifier = {messageIdentifier})
                 INSERT INTO dbo.Inbox (Consumer, MessageIdentifier, ProcessedUtc) VALUES ({consumer}, {messageIdentifier}, SYSUTCDATETIME())
             """, cancellationToken);
    }
}

public static class SqlServerInboxDependencyInjection
{
    public static IServiceCollection AddSqlServerInbox<TDb>(this IServiceCollection services) where TDb : DbContext
    {
        services.RemoveAll<IInbox>();
        services.AddSingleton<IInbox, SqlServerInbox<TDb>>();
        return services;
    }
}
