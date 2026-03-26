namespace SftpPipe.Adapters.BankA;

public class BankARow
{
    public string TXN_ID { get; set; } = "";
    public string SORT_CODE { get; set; } = "";
    public string ACCOUNT { get; set; } = "";
    public decimal AMOUNT { get; set; }
    public string CURRENCY { get; set; } = "";
    public string VALUE_DATE { get; set; } = "";
    public string REFERENCE { get; set; } = "";
    public string STATUS { get; set; } = "";
}