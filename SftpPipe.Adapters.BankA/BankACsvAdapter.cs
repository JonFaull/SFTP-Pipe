using CsvHelper;
using SftpPipe.Core.Interfaces;
using SftpPipe.Core.Models;
using System.Globalization;

namespace SftpPipe.Adapters.BankA;

public class BankACsvAdapter : IFileAdapter
{
    public string Partner => "bank-a";

    public IEnumerable<PaymentRecord> Parse(Stream content)
    {
        using var reader = new StreamReader(content);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        foreach (var row in csv.GetRecords<BankARow>())
        {
            yield return new PaymentRecord(
                TxnId: row.TXN_ID,
                SortCode: row.SORT_CODE,
                Account: row.ACCOUNT,
                Amount: row.AMOUNT,
                Currency: row.CURRENCY,
                ValueDate: DateOnly.ParseExact(row.VALUE_DATE, "yyyyMMdd"),
                Reference: row.REFERENCE,
                Status: row.STATUS
            );
        }
    }
}