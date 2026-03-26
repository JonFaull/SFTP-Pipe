using System;
using System.Collections.Generic;
using System.Text;

namespace SftpPipe.Core.Messages
{
    public record FileDetected(
    string Partner,
    string FilePath,
    DateTime DetectedAt
);
}
