using MassTransit;
using Serilog;
using SftpPipe.Adapters.BankA;
using SftpPipe.Core.Interfaces;
using SftpPipe.Workers.TransformWorker;

var host = Host.CreateDefaultBuilder(args)
    .UseSerilog((ctx, cfg) => cfg
        .WriteTo.Console()
        .WriteTo.Seq(ctx.Configuration["Seq:Url"]!))
    .ConfigureServices((ctx, services) =>
    {
        services.AddSingleton<IFileAdapter, BankACsvAdapter>();

        services.AddMassTransit(x =>
        {
            x.AddConsumer<FileDetectedConsumer>();
            x.UsingRabbitMq((ctx, cfg) =>
            {
                cfg.Host(ctx.GetRequiredService<IConfiguration>()["RabbitMq:Host"]);
                cfg.ConfigureEndpoints(ctx);
            });
        });
    })
    .Build();

await host.RunAsync();