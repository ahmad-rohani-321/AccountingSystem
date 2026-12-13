using AccountingSystem.Data;
using AccountingSystem.Models.Accounts;
using AccountingSystem.Models.Identity;
using AccountingSystem.Models.Inventory;
using AccountingSystem.Models.Settings;
using AccountingSystem.Services;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class SetupController(ApplicationDbContext context, UserManager<User> userManager, SignInManager<User> signInManager, RecoveryCodeService recoveryCodes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return await context.Users.AnyAsync(cancellationToken) ? RedirectToAction("Index", "Auth") : View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(SetupViewModel request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return RedirectToAction("Index", "Auth");
        }

        if (!ModelState.IsValid)
        {
            return View(request);
        }

        var user = new User()
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            UserName = request.UserName.Trim(),
            Email = request.Email.Trim(),
            EmailConfirmed = true
        };
        user.RecoveryCode = recoveryCodes.Protect(user, request.RecoveryCode);
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Code switch
                {
                    nameof(IdentityErrorDescriber.PasswordTooShort) => "پټ نوم باید لږ تر لږه ۶ توري ولري.",
                    nameof(IdentityErrorDescriber.PasswordRequiresUpper) => "پټ نوم باید لږ تر لږه یو لوی انګلیسي توری (A–Z) ولري.",
                    nameof(IdentityErrorDescriber.PasswordRequiresLower) => "پټ نوم باید لږ تر لږه یو کوچنی انګلیسي توری (a–z) ولري.",
                    nameof(IdentityErrorDescriber.PasswordRequiresDigit) => "پټ نوم باید لږ تر لږه یوه شمېره ولري.",
                    nameof(IdentityErrorDescriber.PasswordRequiresNonAlphanumeric) => "پټ نوم باید لږ تر لږه یوه ځانګړې نښه ولري.",
                    nameof(IdentityErrorDescriber.InvalidUserName) => "سم یوزر نوم ولیکئ.",
                    nameof(IdentityErrorDescriber.InvalidEmail) => "د مدیر سم ایمېل ولیکئ.",
                    nameof(IdentityErrorDescriber.DuplicateUserName) => "دا یوزر نوم مخکې ثبت شوی دی.",
                    nameof(IdentityErrorDescriber.DuplicateEmail) => "دا ایمېل مخکې ثبت شوی دی.",
                    _ => "د مدیر حساب جوړ نه شو. معلومات وګورئ او بیا هڅه وکړئ."
                });
            }
            return View(request);
        }

        result = await userManager.AddToRoleAsync(user, SystemRoles.Administrator);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "د مدیر صلاحیت ثبت نه شو. بیا هڅه وکړئ.");
            return View(request);
        }

        var date = DateTime.Now;
        var membership = await context.UserRoles.SingleAsync(x => x.UserId == user.Id, cancellationToken);
        membership.CreationDate = date;

        if (!await context.WareHouses.AnyAsync(cancellationToken))
        {
            context.WareHouses.Add(new WareHouse()
            {
                Name = "عمومي ګدام", Description = "اصلي ګدام د ټولو موادو لپاره دی.",
                CreatedByUserId = user.Id, CreationDate = date
            });
        }

        var walkIn = await context.Accounts.FirstOrDefaultAsync(x => x.AccountTypeID == 10, cancellationToken);
        if (walkIn == null)
        {
            walkIn = new Account()
            {
                Name = "عادي", Code = "Walkin", AccountTypeID = 10, IsActive = true,
                CreatedByUserId = user.Id, CreationDate = date
            };
            context.Accounts.Add(walkIn);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.AccountContacts.AnyAsync(x => x.AccountID == walkIn.ID, cancellationToken))
        {
            context.AccountContacts.Add(new AccountContacts()
            {
                AccountID = walkIn.ID, Address = "", Email = "", FirstPhone = "", NIC = "", SecondPhone = "",
                CreatedByUserId = user.Id, CreationDate = date
            });
        }

        var currencies = await context.Currencies.ToListAsync(cancellationToken);
        if (!currencies.Any(x => x.CurrencySymbole == "AFN"))
        {
            context.Currencies.Add(new Currency()
            {
                CurrencyName = "افغانۍ", CurrencySymbole = "AFN", IsActive = true,
                IsMainCurrency = !currencies.Any(x => x.IsMainCurrency),
                CreatedByUserId = user.Id, CreationDate = date
            });
        }
        if (!currencies.Any(x => x.CurrencySymbole == "USD"))
        {
            context.Currencies.Add(new Currency()
            {
                CurrencyName = "ډالر", CurrencySymbole = "USD", IsActive = true,
                CreatedByUserId = user.Id, CreationDate = date
            });
        }

        var company = await context.Settings.OrderBy(x => x.ID).FirstOrDefaultAsync(cancellationToken);
        if (company == null)
        {
            company = new CompanyInformation() { CreatedByUserId = user.Id, CreationDate = date };
            context.Settings.Add(company);
        }

        company.Name = request.Company.Name.Trim();
        company.Address = request.Company.Address?.Trim();
        company.FirstPhone = request.Company.FirstPhone?.Trim();
        company.SecondPhone = request.Company.SecondPhone?.Trim();
        company.Email = request.Company.Email?.Trim();

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await signInManager.SignInAsync(user, isPersistent: false);
        TempData["ShowLoginSplash"] = true;
        return RedirectToAction("Index", "Home");
    }
}
