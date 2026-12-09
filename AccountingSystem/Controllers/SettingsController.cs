using AccountingSystem.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingSystem.Controllers
{
    [Authorize(Roles = SystemRoles.Administrator)]
    public class SettingsController : Controller
    {
        public IActionResult CompanyInformation() => View();
    }
}
