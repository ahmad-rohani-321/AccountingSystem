using AccountingSystem.Models.Identity;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Controllers.ApiControllers
{
    public partial class ReportsController
    {
        [HttpGet("GetOperationalReportFilters/{report}")]
        [Authorize(Roles = SystemRoles.Administrator)]
        public async Task<ActionResult> GetOperationalReportFilters(string report, CancellationToken cancellationToken)
        {
            var stock = report is "StockCard" or "WarehouseActivity" or "ItemTradeHistory";
            var trading = report is "CreditTrades" or "AccountStatement" or "ItemTradeHistory";
            var payments = report == "PaymentRegister";
            if (!stock && !trading && !payments)
            {
                return BadRequest("راپور ونه موندل سو.");
            }

            var warehouses = stock ? await _context.WareHouses.AsNoTracking().OrderBy(x => x.Name)
                .Select(x => new { x.ID, x.Name }).ToListAsync(cancellationToken) : null;
            var items = stock ? await _context.Items.AsNoTracking().OrderBy(x => x.NativeName)
                .Select(x => new { x.ID, Name = x.NativeName }).ToListAsync(cancellationToken) : null;
            var accounts = trading || payments ? await _context.Accounts.AsNoTracking()
                .Where(x => payments ? x.AccountTypeID == 1 || x.AccountTypeID == 2 : x.AccountTypeID == 3 ||
                    x.AccountTypeID == 4 || x.AccountTypeID == 5 || (report == "ItemTradeHistory" && x.AccountTypeID == 10))
                .OrderBy(x => x.Code).ThenBy(x => x.Name)
                .Select(x => new { x.ID, Name = x.Code + " · " + x.Name }).ToListAsync(cancellationToken) : null;
            var currencies = trading || payments ? await _context.Currencies.AsNoTracking().OrderByDescending(x => x.IsMainCurrency)
                .ThenBy(x => x.CurrencyName).Select(x => new { x.ID, Name = x.CurrencyName }).ToListAsync(cancellationToken) : null;

            return Ok(new { Warehouses = warehouses, Items = items, Accounts = accounts, Currencies = currencies });
        }

        [HttpGet("GetOperationalReport/{report}")]
        [Authorize(Roles = SystemRoles.Administrator)]
        public async Task<ActionResult> GetOperationalReport(string report, string period = "month", DateTime? startDate = null,
            DateTime? endDate = null, int? warehouseId = null, int? itemId = null, int? accountId = null,
            int? currencyId = null, string documentType = "all", CancellationToken cancellationToken = default)
        {
            var allOpenDocuments = report == "CreditTrades" && period == "all";
            var start = DateTime.MinValue;
            var end = DateTime.MaxValue;
            if (!allOpenDocuments && !TryGetDateRange(period, startDate, endDate, out start, out end))
            {
                return BadRequest("صحیح نېټه او موده انتخاب کړئ.");
            }
            if (warehouseId <= 0 || itemId <= 0 || accountId <= 0 || currencyId <= 0 ||
                documentType is not ("all" or "sale" or "purchase"))
            {
                return BadRequest("د راپور لپاره صحیح معلومات انتخاب کړئ.");
            }
            if ((report == "StockCard" && (!warehouseId.HasValue || !itemId.HasValue)) ||
                (report == "AccountStatement" && !accountId.HasValue))
            {
                return BadRequest("د راپور اړین معلومات انتخاب کړئ.");
            }

            var tables = new List<OperationalReportTableViewModel>();

            void AddTable(string title, string[] columns, IEnumerable<object[]> rows)
            {
                tables.Add(new OperationalReportTableViewModel()
                {
                    Title = title,
                    Columns = columns,
                    Rows = rows.ToList()
                });
            }

            if (report is "StockCard" or "WarehouseActivity")
            {
                var movements = await _context.StockTransactions.AsNoTracking()
                    .Where(x => x.CreationDate < end && (!itemId.HasValue || x.StockBalance.ItemID == itemId) &&
                        (!warehouseId.HasValue || x.StockBalance.WarehouseID == warehouseId))
                    .OrderBy(x => x.CreationDate).ThenBy(x => x.ID)
                    .Select(x => new
                    {
                        x.CreationDate, x.TransactionID, x.Quantity, x.Remarks,
                        x.StockBalance.ItemID, x.StockBalance.WarehouseID,
                        Item = x.StockBalance.Item.NativeName, Warehouse = x.StockBalance.Warehouse.Name,
                        BaseUnit = x.StockBalance.Item.Unit.Name, Unit = x.Unit.SubUnit.Name,
                        Factor = x.Unit.ExchangedAmount, Type = x.Transaction.Name
                    }).ToListAsync(cancellationToken);
                if (movements.Any(x => x.Factor <= 0 || x.TransactionID is < 1 or > 13))
                {
                    return BadRequest("د ګدام په تاریخ کې د واحد بدلون یا د معاملې ډول صحیح نه دی.");
                }

                var balances = await _context.StockBalances.AsNoTracking()
                    .Where(x => (!itemId.HasValue || x.ItemID == itemId) &&
                        (!warehouseId.HasValue || x.WarehouseID == warehouseId))
                    .Select(x => new { x.ItemID, x.WarehouseID, Item = x.Item.NativeName,
                        Warehouse = x.Warehouse.Name, BaseUnit = x.Item.Unit.Name })
                    .Distinct().ToListAsync(cancellationToken);
                var entries = movements.ToLookup(x => (x.ItemID, x.WarehouseID));
                var summary = new List<object[]>();
                var history = new List<object[]>();
                foreach (var balance in balances.OrderBy(x => x.Warehouse).ThenBy(x => x.Item))
                {
                    var quantity = entries[(balance.ItemID, balance.WarehouseID)].Select(x => new
                    {
                        Entry = x,
                        Quantity = Math.Round(x.Quantity / x.Factor, Defaults.DefaultDecimals) *
                            (x.TransactionID is 1 or 2 or 5 or 6 or 8 or 12 ? 1 : -1)
                    }).ToList();
                    if (quantity.Count == 0 && report == "WarehouseActivity")
                    {
                        continue;
                    }

                    var opening = quantity.Where(x => x.Entry.CreationDate < start).Sum(x => x.Quantity);
                    var periodEntries = quantity.Where(x => x.Entry.CreationDate >= start).ToList();
                    var closing = opening + periodEntries.Sum(x => x.Quantity);
                    if (report == "StockCard")
                    {
                        summary.Add([balance.Warehouse, balance.Item, balance.BaseUnit, opening,
                            periodEntries.Where(x => x.Quantity > 0).Sum(x => x.Quantity),
                            -periodEntries.Where(x => x.Quantity < 0).Sum(x => x.Quantity), closing]);
                        var running = opening;
                        foreach (var entry in periodEntries)
                        {
                            running += entry.Quantity;
                            history.Add([entry.Entry.CreationDate, entry.Entry.Type, entry.Entry.Quantity, entry.Entry.Unit,
                                entry.Quantity, running, entry.Entry.Remarks]);
                        }
                    }
                    else
                    {
                        decimal Total(params int[] types) => periodEntries.Where(x => types.Contains(x.Entry.TransactionID)).Sum(x => x.Quantity);
                        summary.Add([balance.Warehouse, balance.Item, balance.BaseUnit, opening, Total(1, 2, 3),
                            Total(5), -Total(7), Total(12), -Total(4), Total(8), -Total(10), -Total(9), Total(6, 11, 13), closing]);
                    }
                }

                if (report == "StockCard")
                {
                    AddTable("د جنس موجودي", ["ګدام", "جنس", "اصلي واحد", "پیل", "داخل", "خارج", "پای"], summary);
                    AddTable("د جنس د حرکت تاریخچه", ["نېټه", "ډول", "مقدار", "واحد", "بدلون په اصلي واحد", "پاتې موجودي", "ملاحظات"], history);
                }
                else
                {
                    AddTable("د ګدام فعالیت", ["ګدام", "جنس", "اصلي واحد", "پیل", "نور داخل او خارج (خالص)",
                        "خرید", "فروش", "داخل انتقال", "خارج انتقال", "فروش واپسي", "خرید واپسي", "ضایعات", "اصلاحات (خالص)", "پای"], summary);
                }
            }
            else if (report is "PaymentRegister" or "AccountStatement")
            {
                var payments = report == "PaymentRegister";
                var journal = await _context.JournalEntries.AsNoTracking()
                    .Where(x => x.CreationDate < end && (!payments || x.CreationDate >= start) &&
                        (!accountId.HasValue || x.AccountBalance.AccountID == accountId) &&
                        (!currencyId.HasValue || x.AccountBalance.CurrencyID == currencyId) &&
                        (payments ? x.AccountBalance.Account.AccountTypeID == 1 || x.AccountBalance.Account.AccountTypeID == 2 :
                            x.AccountBalance.Account.AccountTypeID == 3 || x.AccountBalance.Account.AccountTypeID == 4 ||
                            x.AccountBalance.Account.AccountTypeID == 5))
                    .OrderBy(x => x.CreationDate).ThenBy(x => x.ID)
                    .Select(x => new
                    {
                        x.CreationDate, x.TransactionTypeID, x.Credit, x.Debit, x.Balance, x.Remarks,
                        x.AccountBalance.CurrencyID, Currency = x.AccountBalance.Currency.CurrencyName,
                        Account = x.AccountBalance.Account.Name, Type = x.TransactionType.TypeName
                    }).ToListAsync(cancellationToken);

                if (payments)
                {
                    var movements = journal.Where(x => x.TransactionTypeID != 1).ToList();
                    AddTable("د اسعارو او معاملې له مخې مجموعه", ["اسعار", "ډول", "رسید", "بردګي", "خالص"],
                        movements.GroupBy(x => new { x.CurrencyID, x.Currency, x.TransactionTypeID, x.Type })
                            .OrderBy(x => x.Key.Currency).ThenBy(x => x.Key.Type)
                            .Select(x => new object[] { x.Key.Currency, x.Key.Type, x.Sum(y => y.Credit), x.Sum(y => y.Debit),
                                x.Sum(y => y.Credit - y.Debit) }));
                    AddTable("نقدي او بانکي حرکتونه", ["نېټه", "حساب", "اسعار", "ډول", "رسید", "بردګي", "ملاحظات"],
                        movements.Select(x => new object[] { x.CreationDate, x.Account, x.Currency, x.Type, x.Credit, x.Debit, x.Remarks }));
                }
                else
                {
                    var summary = new List<object[]>();
                    var history = new List<object[]>();
                    foreach (var group in journal.GroupBy(x => new { x.CurrencyID, x.Currency }).OrderBy(x => x.Key.Currency))
                    {
                        var opening = group.Where(x => x.CreationDate < start).Sum(x => x.TransactionTypeID == 1 ? x.Balance : x.Credit - x.Debit);
                        var running = opening;
                        foreach (var entry in group.Where(x => x.CreationDate >= start))
                        {
                            running += entry.TransactionTypeID == 1 ? entry.Balance : entry.Credit - entry.Debit;
                            history.Add([entry.CreationDate, entry.Account, entry.Currency, entry.Type, entry.Credit, entry.Debit, running, entry.Remarks]);
                        }
                        summary.Add([group.Key.Currency, opening, running]);
                    }

                    AddTable("د حساب مجموعه", ["اسعار", "د پیل بلانس", "د پای بلانس"], summary);
                    AddTable("د حساب معاملې", ["نېټه", "حساب", "اسعار", "ډول", "رسید", "بردګي", "بلانس", "ملاحظات"], history);
                    var documents = await GetOpenDocuments(null, null, accountId, currencyId, "all", cancellationToken);
                    AddOpenDocumentTables(documents, AddTable);
                }
            }
            else if (report == "CreditTrades")
            {
                var documents = await GetOpenDocuments(allOpenDocuments ? null : start, allOpenDocuments ? null : end, accountId, currencyId, documentType, cancellationToken);
                AddOpenDocumentTables(documents, AddTable);
            }
            else if (report == "ItemTradeHistory")
            {
                var rows = await GetItemTrades(start, end, accountId, currencyId, itemId, warehouseId, documentType, cancellationToken);
                AddTable("د اجناسو خرید او فروش", ["نېټه", "ډول", "شمېره", "حساب", "جنس", "ګدام", "واحد", "مقدار",
                    "مقدار په اصلي واحد", "في بیه", "د اصلي واحد بیه", "مجموعه", "ګټه", "اسعار", "حالت"],
                    rows.OrderByDescending(x => x.Date).ThenByDescending(x => x.Number)
                        .Select(x => new object[] { x.Date, x.DocumentType, x.Number, x.Account, x.Item, x.Warehouse, x.Unit,
                            x.Quantity, x.UnitFactor > 0 ? Math.Round(x.Quantity / x.UnitFactor, Defaults.DefaultDecimals) : null,
                            x.UnitPrice, x.UnitFactor > 0 ? Math.Round(x.UnitPrice * x.UnitFactor, Defaults.DefaultDecimals) : null,
                            x.Total, x.Profit, x.Currency, x.IsRefunded ? "واپسي ثبت سوې" : "ثبت سوی" }));
            }
            else
            {
                return BadRequest("راپور ونه موندل سو.");
            }

            return Ok(new { Tables = tables });
        }

        private async Task<List<ReportDocumentViewModel>> GetOpenDocuments(DateTime? start, DateTime? end, int? accountId,
            int? currencyId, string documentType, CancellationToken cancellationToken)
        {
            var documents = new List<ReportDocumentViewModel>();
            if (documentType != "purchase")
            {
                documents.AddRange(await _context.Sales.AsNoTracking()
                    .Where(x => !x.IsHolded && x.RemainingAmount > 0 &&
                        (!start.HasValue || x.CreationDate >= start) && (!end.HasValue || x.CreationDate < end) &&
                        (!accountId.HasValue || x.AccountID == accountId) && (!currencyId.HasValue || x.CurrencyID == currencyId))
                    .Select(x => new ReportDocumentViewModel()
                    {
                        DocumentType = "فروش", IsRefunded = x.IsRefunded, Number = x.SaleNo, Date = x.CreationDate, Account = x.Account.Name,
                        AccountID = x.AccountID, CurrencyID = x.CurrencyID, Currency = x.Currency.CurrencyName,
                        Total = x.TotalAmount, Paid = x.ReceivedAmount, Remaining = x.RemainingAmount
                    }).ToListAsync(cancellationToken));
            }
            if (documentType != "sale")
            {
                documents.AddRange(await _context.Purchases.AsNoTracking()
                    .Where(x => !x.IsHolded && x.RemainingAmount > 0 &&
                        (!start.HasValue || x.CreationDate >= start) && (!end.HasValue || x.CreationDate < end) &&
                        (!accountId.HasValue || x.AccountID == accountId) && (!currencyId.HasValue || x.CurrencyID == currencyId))
                    .Select(x => new ReportDocumentViewModel()
                    {
                        DocumentType = "خرید", IsRefunded = x.IsRefunded, Number = x.PurchaseNo, Date = x.CreationDate, Account = x.Account.Name,
                        AccountID = x.AccountID, CurrencyID = x.CurrencyID, Currency = x.Currency.CurrencyName,
                        Total = x.TotalAmount, Paid = x.ReceivedAmount, Remaining = x.RemainingAmount
                    }).ToListAsync(cancellationToken));
            }
            return documents;
        }

        private static void AddOpenDocumentTables(List<ReportDocumentViewModel> documents,
            Action<string, string[], IEnumerable<object[]>> addTable)
        {
            var today = DateTime.UtcNow.AddMinutes(270).Date;
            addTable("اوسنی پاتې مبلغ د حساب او اسعارو له مخې", ["ډول", "حساب", "اسعار", "د اسنادو شمېر", "پاتې مبلغ"],
                documents.GroupBy(x => new { x.DocumentType, x.AccountID, x.Account, x.CurrencyID, x.Currency })
                    .OrderBy(x => x.Key.DocumentType).ThenBy(x => x.Key.Account)
                    .Select(x => new object[] { x.Key.DocumentType, x.Key.Account, x.Key.Currency, x.Count(), x.Sum(y => y.Remaining) }));
            addTable("اوسني خلاص اسناد", ["ډول", "شمېره", "نېټه", "حساب", "اسعار", "ټول مبلغ", "تادیه سوی", "پاتې مبلغ", "له ثبت څخه ورځې", "حالت"],
                documents.OrderBy(x => x.Date).ThenBy(x => x.Number).Select(x => new object[]
                    { x.DocumentType, x.Number, x.Date, x.Account, x.Currency, x.Total, x.Paid, x.Remaining, Math.Max(0, (today - x.Date.Date).Days),
                        x.IsRefunded ? "واپسي ثبت سوې" : "ثبت سوی" }));
        }

        private async Task<List<ReportItemTransactionViewModel>> GetItemTrades(DateTime start, DateTime end, int? accountId,
            int? currencyId, int? itemId, int? warehouseId, string documentType, CancellationToken cancellationToken)
        {
            var rows = new List<ReportItemTransactionViewModel>();
            if (documentType != "purchase")
            {
                rows.AddRange(await _context.SalesDetails.AsNoTracking()
                    .Where(x => !x.Sale.IsHolded && x.Sale.CreationDate >= start && x.Sale.CreationDate < end &&
                        (!accountId.HasValue || x.Sale.AccountID == accountId) && (!currencyId.HasValue || x.Sale.CurrencyID == currencyId) &&
                        (!itemId.HasValue || x.ItemID == itemId) && (!warehouseId.HasValue || x.WarehouseID == warehouseId))
                    .Select(x => new ReportItemTransactionViewModel()
                    {
                        DocumentType = "فروش", IsRefunded = x.Sale.IsRefunded, Number = x.Sale.SaleNo, Date = x.Sale.CreationDate, Account = x.Sale.Account.Name,
                        Currency = x.Sale.Currency.CurrencyName, Item = x.Item.NativeName, Warehouse = x.Warehouse.Name,
                        Unit = x.UnitConversion.SubUnit.Name, UnitFactor = x.UnitConversion.ExchangedAmount, Quantity = x.Quantity,
                        UnitPrice = x.PerPrice, Total = x.TotalPrice, Profit = x.Profit
                    }).ToListAsync(cancellationToken));
            }
            if (documentType != "sale")
            {
                rows.AddRange(await _context.PurchaseDetails.AsNoTracking()
                    .Where(x => !x.Purchase.IsHolded && x.Purchase.CreationDate >= start && x.Purchase.CreationDate < end &&
                        (!accountId.HasValue || x.Purchase.AccountID == accountId) && (!currencyId.HasValue || x.Purchase.CurrencyID == currencyId) &&
                        (!itemId.HasValue || x.ItemID == itemId) && (!warehouseId.HasValue || x.WarehouseID == warehouseId))
                    .Select(x => new ReportItemTransactionViewModel()
                    {
                        DocumentType = "خرید", IsRefunded = x.Purchase.IsRefunded, Number = x.Purchase.PurchaseNo, Date = x.Purchase.CreationDate, Account = x.Purchase.Account.Name,
                        Currency = x.Purchase.Currency.CurrencyName, Item = x.Item.NativeName, Warehouse = x.Warehouse.Name,
                        Unit = x.UnitConversion.SubUnit.Name, UnitFactor = x.UnitConversion.ExchangedAmount, Quantity = x.Quantity,
                        UnitPrice = x.PerPrice, Total = x.TotalPrice
                    }).ToListAsync(cancellationToken));
            }
            return rows;
        }
    }
}
