using Serilog;
using SftpPipe.Workers.LedgerWorker;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((ctx, cfg) => cfg
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:Url"]!))
    .ConfigureServices((ctx, services) =>
    {
        services.AddHttpClient("ledger", client =>
        {
            var url = ctx.Configuration["LedgerApi:BaseUrl"]
                ?? throw new Exception("LedgerApi:BaseUrl not configured");
            client.BaseAddress = new Uri(url);
        });

        services.AddHostedService<OutboxRelayService>();
    })
    .Build();

await host.RunAsync();