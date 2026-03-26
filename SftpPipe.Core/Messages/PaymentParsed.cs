using System;
using System.Collections.Generic;
using System.Text;

namespace SftpPipe.Core.Messages;

public record PaymentParsed(
    string Partner,
    DateTime ParsedAt
);