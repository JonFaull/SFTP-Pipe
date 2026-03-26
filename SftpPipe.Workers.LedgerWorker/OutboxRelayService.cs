using Dapper;
using Npgsql;
using SftpPipe.Core.Models;
using System.Net.Http.Json;
using System.Text.Json;

namespace SftpPipe.Workers.LedgerWorker;

public class OutboxRelayService : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpFactory;
    private readonly ILogger<OutboxRelayService> _log;

    public OutboxRelayService(IConfiguration config,
      IHttpClientFactory httpFactory, ILogger<OutboxRelayService> log)
      => (_config, _httpFactory, _log) = (config, httpFactory, log);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _log.LogInformation("Ledger Worker started");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxAsync(ct);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Outbox relay failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), ct);
        }
    }

    private async Task ProcessOutboxAsync(CancellationToken ct)
    {
        var http = _httpFactory.CreateClient("ledger");

        await using var conn = new NpgsqlConnection(
            _config.GetConnectionString("Postgres"));
        await conn.OpenAsync(ct);

        var pending = await conn.QueryAsync<OutboxEntry>(@"
            SELECT id AS ""Id"",
                   event_type AS ""EventType"",
                   payload AS ""Payload"",
                   published AS ""Published"",
                   created_at AS ""CreatedAt""
            FROM outbox
            WHERE published = FALSE
            LIMIT 50");

        foreach (var entry in pending)
        {
            var payment = JsonSerializer
                .Deserialize<PaymentRecord>(entry.Payload)!;

            var response = await http.PostAsJsonAsync(
                "/ledger/payments",
                new { payment.TxnId }, ct);

            if (response.IsSuccessStatusCode)
            {
                await conn.ExecuteAsync(
                    "UPDATE outbox SET published = TRUE WHERE id = @Id",
                    new { entry.Id });

                _log.LogInformation("Posted {TxnId} to ledger", payment.TxnId);
            }
            else
            {
                _log.LogWarning("Ledger rejected {TxnId} — will retry",
                    payment.TxnId);
            }
        }
    }
}

public class OutboxEntry
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = "";
    public string Payload { get; set; } = "";
    public bool Published { get; set; }
    public DateTime CreatedAt { get; set; }
}