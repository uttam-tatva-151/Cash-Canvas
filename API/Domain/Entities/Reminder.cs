using System;
using System.Collections.Generic;
using CashCanvas.Core.Entities;

namespace CashCanvas.Data.Models
{
    public partial class Reminder
    {
        public Guid ReminderId { get; set; }

        public Guid BillId { get; set; }

        public Guid UserId { get; set; }

        public DateTime ReminderDate { get; set; }

        public string? Notes { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? ModifiedAt { get; set; }

        public bool IsContinued { get; set; }

        public virtual Bill Bill { get; set; } = null!;

        public virtual User User { get; set; } = null!;
    }
}
