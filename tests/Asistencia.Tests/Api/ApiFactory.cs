using System.Collections.Concurrent;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Asistencia.Tests.Api;

/// <summary>Levanta la API real con una base SQLite temporal y un reloj controlado.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string TokenAgente = "token-agente-andina-desarrollo";
    public const string TokenCoordinador = "token-coordinador-desarrollo";

    private readonly string _base = Path.Combine(Path.GetTempPath(), $"asistencia-{Guid.NewGuid():N}.db");

    private string Cadena => $"Data Source={_base}"; // con grupo de conexiones, igual que la API

    public FakeTimeProvider Reloj { get; } = new(new DateTimeOffset(2026, 11, 28, 15, 0, 0, TimeSpan.Zero));

    public int SolicitudesSinteticas { get; init; }

    public CapturaRegistros? Registros { get; init; }

    public HttpClient Cliente(string? token = TokenAgente)
    {
        var cliente = CreateClient();
        if (token is not null)
        {
            cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return cliente;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configuracion) => configuracion.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:Asistencia"] = Cadena,
                ["Semilla:SolicitudesAN8120"] = SolicitudesSinteticas.ToString()
            }));

        if (Registros is not null)
        {
            builder.ConfigureLogging(registro => registro
                .AddProvider(Registros)
                .AddFilter<CapturaRegistros>(null, LogLevel.Trace));
        }

        builder.ConfigureTestServices(servicios => servicios.AddSingleton<TimeProvider>(Reloj));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        using (var conexion = new SqliteConnection(Cadena))
        {
            SqliteConnection.ClearPool(conexion); // suelta el archivo antes de borrarlo (necesario en Windows)
        }

        foreach (var archivo in new[] { _base, $"{_base}-wal", $"{_base}-shm" })
        {
            File.Delete(archivo);
        }
    }
}

/// <summary>Guarda todo lo que la aplicación registra, para revisar que no haya datos personales.</summary>
public sealed class CapturaRegistros : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _lineas = new();

    public IReadOnlyCollection<string> Lineas => _lineas;

    public ILogger CreateLogger(string categoryName) => new Registrador(_lineas, categoryName);

    public void Dispose()
    {
    }

    private sealed class Registrador(ConcurrentQueue<string> lineas, string categoria) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            lineas.Enqueue($"{categoria}: {formatter(state, exception)} {exception}");
    }
}