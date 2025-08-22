using System;
using System.Collections.Generic;

namespace CashCanvas.Core.Entities
{
    public partial class AuditLog
    {
        public int AuditLogId { get; set; }

        public string TableName { get; set; } = null!;

        public string ActionType { get; set; } = null!;

        public string RecordId { get; set; } = null!;

        public string ChangedBy { get; set; } = null!;

        public DateTime ChangedAt { get; set; }

        public string OldValues { get; set; } = null!;

        public string NewValues { get; set; } = null!;

        public string Query { get; set; } = null!;
    }
}
