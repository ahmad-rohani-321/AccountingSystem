namespace AccountingSystem.ViewModels
{
    public class OperationalReportTableViewModel
    {
        public string Title { get; set; }
        public string[] Columns { get; set; }
        public IEnumerable<object[]> Rows { get; set; }
    }

    public class ReportDocumentViewModel
    {
        public string DocumentType { get; set; }
        public bool IsRefunded { get; set; }
        public int Number { get; set; }
        public DateTime Date { get; set; }
        public string Account { get; set; }
        public string Currency { get; set; }
        public decimal Total { get; set; }
        public decimal Paid { get; set; }
        public decimal Remaining { get; set; }
        public int AccountID { get; set; }
        public int CurrencyID { get; set; }
    }

    public class ReportItemTransactionViewModel
    {
        public string DocumentType { get; set; }
        public bool IsRefunded { get; set; }
        public int Number { get; set; }
        public DateTime Date { get; set; }
        public string Account { get; set; }
        public string Currency { get; set; }
        public string Item { get; set; }
        public string Warehouse { get; set; }
        public string Unit { get; set; }
        public decimal UnitFactor { get; set; }
        public decimal Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Total { get; set; }
        public decimal? Profit { get; set; }
    }
}
