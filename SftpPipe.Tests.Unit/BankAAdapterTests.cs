using SftpPipe.Adapters.BankA;
using System.Text;

namespace SftpPipe.Tests.Unit;

public class BankAAdapterTests
{
    private readonly BankACsvAdapter _adapter = new();

    [Fact]
    public void Parse_ValidCsv_ReturnsCorrectRecordCount()
    {
        var csv = """
            TXN_ID,SORT_CODE,ACCOUNT,AMOUNT,CURRENCY,VALUE_DATE,REFERENCE,STATUS
            TXN001,20-18-53,12345678,1500.00,EUR,20260324,INV-001,SETTLED
            TXN002,20-18-53,87654321,250.50,EUR,20260324,INV-002,SETTLED
            """;

        var result = _adapter.Parse(ToStream(csv)).ToList();

        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void Parse_ValidCsv_MapsAmountCorrectly()
    {
        var csv = """
            TXN_ID,SORT_CODE,ACCOUNT,AMOUNT,CURRENCY,VALUE_DATE,REFERENCE,STATUS
            TXN001,20-18-53,12345678,1500.00,EUR,20260324,INV-001,SETTLED
            """;

        var result = _adapter.Parse(ToStream(csv)).First();

        Assert.Equal(1500.00m, result.Amount);
        Assert.Equal("EUR", result.Currency);
        Assert.Equal(new DateOnly(2026, 3, 24), result.ValueDate);
    }

    [Fact]
    public void Parse_EmptyFile_ReturnsNoRecords()
    {
        var csv = "TXN_ID,SORT_CODE,ACCOUNT,AMOUNT,CURRENCY,VALUE_DATE,REFERENCE,STATUS\n";

        var result = _adapter.Parse(ToStream(csv)).ToList();

        Assert.Empty(result);
    }

    private static Stream ToStream(string content)
        => new MemoryStream(Encoding.UTF8.GetBytes(content));
}