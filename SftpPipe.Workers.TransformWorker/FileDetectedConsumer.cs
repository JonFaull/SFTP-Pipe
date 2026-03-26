using Dapper;
using MassTransit;
using Npgsql;
using Renci.SshNet;
using SftpPipe.Adapters.BankA;
using SftpPipe.Core.Interfaces;
using SftpPipe.Core.Messages;
using System.Text.Json;

namespace SftpPipe.Workers.TransformWorker;

public class FileDetectedConsumer : IConsumer<FileDetected>
{
    private readonly IEnumerable<IFileAdapter> _adapters;
    private readonly IConfiguration _config;
    private readonly ILogger<FileDetectedConsumer> _log;

    public FileDetectedConsumer(IEnumerable<IFileAdapter> adapters,
        IConfiguration config, ILogger<FileDetectedConsumer> log)
        => (_adapters, _config, _log) = (adapters, config, log);

    public async Task Consume(ConsumeContext<FileDetected> context)
    {
        var msg = context.Message;
        _log.LogInformation("Processing {File} from {Partner}",
            msg.FilePath, msg.Partner);

        var adapter = _adapters.FirstOrDefault(a => a.Partner == msg.Partner)
            ?? throw new InvalidOperationException(
                $"No adapter found for partner {msg.Partner}");

        var stream = DownloadFile(msg.FilePath);
        var records = adapter.Parse(stream).ToList();

        _log.LogInformation("Parsed {Count} records", records.Count);

        await using var conn = new NpgsqlConnection(
            _config.GetConnectionString("Postgres"));
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        foreach (var payment in records)
        {
            await conn.ExecuteAsync(@"
    INSERT INTO payments
        (txn_id, sort_code, account, amount, currency,
         value_date, reference, status)
    VALUES
        (@TxnId, @SortCode, @Account, @Amount, @Currency,
         @ValueDate, @Reference, @Status)
    ON CONFLICT (txn_id) DO NOTHING",
     new
     {
         payment.TxnId,
         payment.SortCode,
         payment.Account,
         payment.Amount,
         payment.Currency,
         ValueDate = payment.ValueDate.ToDateTime(TimeOnly.MinValue),
         payment.Reference,
         payment.Status
     }, tx);

            await conn.ExecuteAsync(@"
                INSERT INTO outbox (event_type, payload)
                VALUES ('PaymentParsed', @Payload::jsonb)",
                new { Payload = JsonSerializer.Serialize(payment) }, tx);
        }

        await tx.CommitAsync();
        _log.LogInformation("Committed {Count} payments to DB", records.Count);
    }

    private Stream DownloadFile(string path)
    {
        using var client = new SftpClient(
            _config["Sftp:Host"]!,
            int.Parse(_config["Sftp:Port"]!),
            _config["Sftp:User"]!,
            _config["Sftp:Pass"]!);

        client.Connect();
        var ms = new MemoryStream();
        client.DownloadFile(path, ms);
        ms.Position = 0;
        client.Disconnect();
        return ms;
    }
}