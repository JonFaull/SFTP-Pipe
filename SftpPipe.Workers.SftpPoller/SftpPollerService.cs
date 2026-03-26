using MassTransit;
using Renci.SshNet;
using SftpPipe.Core.Messages;

namespace SftpPipe.Workers.SftpPoller;

public class SftpPollerService : BackgroundService
{
    private readonly IConfiguration _config;
    private readonly IBus _bus;
    private readonly ILogger<SftpPollerService> _log;

    public SftpPollerService(IConfiguration config, IBus bus,
        ILogger<SftpPollerService> log)
        => (_config, _bus, _log) = (config, bus, log);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _log.LogInformation("SFTP Poller started");

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await PollAsync(ct);
            }
            catch (Exception ex)
            {
                _log.LogError(ex, "Poll cycle failed");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), ct);
        }
    }

    private async Task PollAsync(CancellationToken ct)
    {
        var host = _config["Sftp:Host"]!;
        var port = int.Parse(_config["Sftp:Port"]!);
        var user = _config["Sftp:User"]!;
        var pass = _config["Sftp:Pass"]!;
        var path = _config["Sftp:Path"]!;

        using var client = new SftpClient(host, port, user, pass);
        client.Connect();

        var files = client.ListDirectory(path)
            .Where(f => f.Name.EndsWith(".csv") && !f.Name.StartsWith("."))
            .ToList();

        _log.LogInformation("Found {Count} file(s) on SFTP", files.Count);

        foreach (var file in files)
        {
            _log.LogInformation("Detected {File}", file.Name);

            await _bus.Publish(new FileDetected(
                Partner: "bank-a",
                FilePath: file.FullName,
                DetectedAt: DateTime.UtcNow), ct);
        }

        client.Disconnect();
    }
}