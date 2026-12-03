using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace backend_fullstacktest.Tests.Integration;

/// <summary>
/// Sobe a API completa em memória para os testes HTTP.
/// Usa um SQLite em memória exclusivo (compartilhado pelo nome) e um relógio fixo.
/// </summary>
public sealed class InvestmentApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateOnly Today = new(2026, 6, 15);

    private readonly string _connectionString =
        $"DataSource=file:investments-{Guid.NewGuid()};mode=memory;cache=shared";

    private readonly SqliteConnection _keepAliveConnection;

    public InvestmentApiFactory()
    {
        // O banco em memória existe enquanto houver ao menos uma conexão aberta.
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _connectionString);

        builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(Today)));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAliveConnection.Dispose();
        }
    }
}
