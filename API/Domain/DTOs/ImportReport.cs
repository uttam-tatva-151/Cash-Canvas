namespace CashCanvas.Core.DTOs
{
    public class ImportReport
    {
        public int TotalRows { get; set; }
        public int SuccessCount { get; set; }
        public int ErrorCount { get; set; }
        public List<ImportError> Errors { get; set; } = [];
        public byte[] ExcelOfDirtyData { get; set; } = [];
        public class ImportError
        {
            public int RowNumber { get; set; }
            public List<string> FieldErrors { get; set; } = [];
            public string RawRow { get; set; } = string.Empty;
        }
    }
}

