using AccountingSystem.Data;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Controllers
{
    [Microsoft.AspNetCore.Authorization.Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Sales)]
    public class SaleController : Controller
    {
        public IActionResult Index() => View();
        public IActionResult NewSale() => View();
        public IActionResult EditSale(int saleId) => View(saleId);

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Invoice(int saleId, bool print, bool newSale,
            [FromServices] ApplicationDbContext context, CancellationToken cancellationToken)
        {
            var invoice = await context.Sales.AsNoTracking()
                .Where(x => x.ID == saleId)
                .Select(x => new SaleInvoiceViewModel()
                {
                    SaleNo = x.SaleNo,
                    SaleDate = x.CreationDate,
                    CustomerName = x.Account.Name,
                    CustomerCode = x.Account.Code,
                    PreviousBalance = context.JournalEntries
                        .Where(entry => entry.AccountBalance.AccountID == x.AccountID &&
                            entry.AccountBalance.CurrencyID == x.CurrencyID && entry.Credit > 0 &&
                            ((entry.TransactionTypeID == 5 && entry.Remarks == ("فروش نمبر: " + x.SaleNo + " | " + (x.Remarks ?? ""))) ||
                             (entry.TransactionTypeID == 8 && entry.Remarks.StartsWith("فروش تغیر شمېره: " + x.ID + " |"))))
                        .OrderByDescending(entry => entry.ID)
                        .Select(entry => (decimal?)(entry.Balance - entry.Credit))
                        .FirstOrDefault(),
                    CurrencyName = x.Currency.CurrencyName,
                    TotalAmount = x.TotalAmount,
                    ReceivedAmount = x.ReceivedAmount,
                    RemainingAmount = x.RemainingAmount,
                    IsHolded = x.IsHolded,
                    IsRefunded = x.IsRefunded,
                    Remarks = x.Remarks
                }).FirstOrDefaultAsync(cancellationToken);
            if (invoice == null)
            {
                return NotFound("فروش ونه موندل سو");
            }

            invoice.Company = await context.Settings.AsNoTracking()
                .OrderBy(x => x.ID)
                .Select(x => new CompanyInformationViewModel()
                {
                    Name = x.Name,
                    Address = x.Address,
                    FirstPhone = x.FirstPhone,
                    SecondPhone = x.SecondPhone,
                    Email = x.Email,
                    Logo = x.Logo
                }).FirstOrDefaultAsync(cancellationToken);

            var items = await context.SalesDetails.AsNoTracking()
                .Where(x => x.SaleID == saleId)
                .OrderBy(x => x.ID)
                .Select(x => new
                {
                    x.ItemID, ItemName = x.Item.NativeName, UnitID = x.UnitConversion.SubUnitID,
                    UnitName = x.UnitConversion.SubUnit.Name, x.Quantity, x.PerPrice, x.TotalPrice, x.Remarks
                }).ToListAsync(cancellationToken);

            invoice.Items = items.GroupBy(x => new
                {
                    x.ItemID, x.ItemName, x.UnitID, x.UnitName, x.PerPrice,
                    Remarks = string.IsNullOrWhiteSpace(x.Remarks) ? null : x.Remarks
                })
                .Select(x => new SaleInvoiceItemViewModel()
                {
                    ItemName = x.Key.ItemName,
                    UnitName = x.Key.UnitName,
                    Quantity = x.Sum(i => i.Quantity),
                    PerPrice = x.Key.PerPrice,
                    TotalPrice = x.Sum(i => i.TotalPrice),
                    Remarks = x.Key.Remarks
                }).ToList();

            ViewData["Print"] = print;
            ViewData["NewSale"] = newSale;
            return View(invoice);
        }
    }
}
