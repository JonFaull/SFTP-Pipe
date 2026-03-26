using System;
using System.Collections.Generic;
using System.Text;

namespace SftpPipe.Core.Models;

public record PaymentRecord(
    string TxnId,
    string SortCode,
    string Account,
    decimal Amount,
    string Currency,
    DateOnly ValueDate,
    string Reference,
    string Status
);