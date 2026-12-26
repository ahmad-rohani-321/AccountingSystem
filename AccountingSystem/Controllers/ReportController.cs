using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingSystem.Controllers
{
    [Authorize]
    public class ReportController : Controller
    {
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Sales)]
        public IActionResult SalesDashboard() => View();
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Purchases)]
        public IActionResult PurchasesDashboard() => View();
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Finance)]
        public IActionResult AccountBalancesDashboard() => View();

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.ShareAdministrators)]
        public IActionResult BalanceSheet() => View();

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult StockCard() => View("OperationalReport", model: "د جنس د موجودۍ کارت");

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult WarehouseActivity() => View("OperationalReport", model: "د ګدام فعالیت");

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult PaymentRegister() => View("OperationalReport", model: "د تادیاتو راپور");

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult CreditTrades() => View("OperationalReport", model: "پور خرید او فروش");

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult AccountStatement() => View("OperationalReport", model: "د حساب صورت");

        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult ItemTradeHistory() => View("OperationalReport", model: "د اجناسو خرید او فروش تاریخچه");

    }
}
