using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AccountingSystem.Controllers;

[Authorize]
public class MessagingController : Controller
{
    public IActionResult Index() => View();
}