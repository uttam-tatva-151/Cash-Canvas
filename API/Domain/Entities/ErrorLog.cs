using System;
using System.Collections.Generic;

namespace CashCanvas.Data.Models
{
    /// <summary>
    /// This table logs application errors and exception events. Each row stores the error details, including the message, stack trace, type, time of occurrence, status code, controller/action context, resolution status, and number of occurrences. Deduplication and counting of repeated errors is handled by triggers.
    /// </summary>
    public partial class ErrorLog
    {
        public Guid ErrorId { get; set; }

        public string ErrorMessage { get; set; } = null!;

        public string? StackTrace { get; set; }

        public string ExceptionType { get; set; } = null!;

        public DateTime ErrorOccurAt { get; set; }

        public string StatusCode { get; set; } = null!;

        public string? ControllerName { get; set; }

        public string? ActionName { get; set; }

        public bool IsSolved { get; set; }

        public DateTime? SolvedAt { get; set; }

        public Guid? SolvedBy { get; set; }

        /// <summary>
        /// Counts how many times this specific error has occurred (duplicates are incremented by trigger).
        /// </summary>
        public int ErrorOccurCount { get; set; }
    }
}
