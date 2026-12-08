namespace AccountingSystem.ViewModels;

public record BalanceSheetLine(string Section, string Group, string Name, string Code, decimal Amount);

public record BalanceSheetSnapshot(DateTime Date, List<BalanceSheetLine> Rows, List<string> Warnings)
{
    public decimal Assets => Rows.Where(x => x.Section == "assets").Sum(x => x.Amount);
    public decimal Liabilities => Rows.Where(x => x.Section == "liabilities").Sum(x => x.Amount);
    public decimal Equity => Rows.Where(x => x.Section == "equity").Sum(x => x.Amount);
    public decimal LiabilitiesAndEquity => Liabilities + Equity;
    public decimal Difference => Assets - LiabilitiesAndEquity;
}
