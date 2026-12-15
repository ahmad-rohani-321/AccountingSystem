namespace AccountingSystem.ViewModels
{
    public class SaleInvoiceViewModel
    {
        public CompanyInformationViewModel Company { get; set; }
        public int SaleNo { get; set; }
        public DateTime SaleDate { get; set; }
        public string CustomerName { get; set; }
        public string CustomerCode { get; set; }
        public decimal? PreviousBalance { get; set; }
        public string CurrencyName { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal ReceivedAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public bool IsHolded { get; set; }
        public bool IsRefunded { get; set; }
        public string Remarks { get; set; }
        public List<SaleInvoiceItemViewModel> Items { get; set; }
    }

    public class SaleInvoiceItemViewModel
    {
        public string ItemName { get; set; }
        public string UnitName { get; set; }
        public decimal Quantity { get; set; }
        public decimal PerPrice { get; set; }
        public decimal TotalPrice { get; set; }
        public string Remarks { get; set; }
    }
}
