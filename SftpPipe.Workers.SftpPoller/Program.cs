using MassTransit;
using Serilog;
using SftpPipe.Workers.SftpPoller;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((ctx, cfg) => cfg
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:Url"]!))
    .ConfigureServices((ctx, services) =>
    {
        services.AddMassTransit(x =>
        {
            x.UsingRabbitMq((ctx, cfg) =>
            {
                cfg.Host(ctx.GetRequiredService<IConfiguration>()["RabbitMq:Host"]);
            });
        });
        services.AddHostedService<SftpPollerService>();
    })
    .Build();

await host.RunAsync();