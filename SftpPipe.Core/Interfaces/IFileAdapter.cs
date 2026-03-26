using SftpPipe.Core.Models;

namespace SftpPipe.Core.Interfaces;

public interface IFileAdapter
{
    string Partner { get; }
    IEnumerable<PaymentRecord> Parse(Stream content);
}