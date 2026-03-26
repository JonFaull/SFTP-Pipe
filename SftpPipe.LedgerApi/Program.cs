using Dapper;
using Npgsql;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .WriteTo.Console()
    .WriteTo.Seq(ctx.Configuration["Seq:Url"]!));

var app = builder.Build();

app.MapPost("/ledger/payments", async (PaymentRequest req, IConfiguration config) =>
{
    await using var conn = new NpgsqlConnection(
        config.GetConnectionString("Postgres"));

    await conn.ExecuteAsync(@"
        UPDATE payments
        SET posted_to_ledger = TRUE
        WHERE txn_id = @TxnId", new { req.TxnId });

    return Results.Ok(new { req.TxnId, Status = "POSTED" });
});

app.MapGet("/ledger/payments", async (IConfiguration config) =>
{
    await using var conn = new NpgsqlConnection(
        config.GetConnectionString("Postgres"));

    var payments = await conn.QueryAsync(
        "SELECT * FROM payments WHERE posted_to_ledger = TRUE");

    return Results.Ok(payments);
});

app.Run();

public record PaymentRequest(string TxnId);