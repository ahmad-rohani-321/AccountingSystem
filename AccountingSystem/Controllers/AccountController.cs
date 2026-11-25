using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingSystem.Controllers
{
    [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Finance)]
    public class AccountController : Controller
    {
        public IActionResult Index() => View();
        public IActionResult Accounts() => View();
        public IActionResult Contributors() => View();
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult Shares(int accountId) => View(accountId);
        [Authorize(Roles = AccountingSystem.Models.Identity.SystemRoles.Administrator)]
        public IActionResult SharesDivider() => View();
    }
}
