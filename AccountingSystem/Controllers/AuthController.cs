using Microsoft.EntityFrameworkCore;
using AccountingSystem.Data;
using AccountingSystem.Models.Identity;
using AccountingSystem.Services;
using AccountingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AccountingSystem.Controllers
{
    public class AuthController(SignInManager<User> signInManager, ApplicationDbContext dbContext, IDataProtectionProvider dataProtectionProvider, RecoveryCodeService recoveryCodes) : Controller
    {
        private const string RecoveryCookie = "AccountingSystem.PasswordRecovery";
        private static readonly TimeSpan RecoveryLifetime = TimeSpan.FromMinutes(10);
        private readonly ITimeLimitedDataProtector _recoveryProtector = dataProtectionProvider
            .CreateProtector("AccountingSystem.PasswordRecovery").ToTimeLimitedDataProtector();

        private sealed record RecoveryGrant(string UserId, string Token);

        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly SignInManager<User> _signInManager = signInManager;

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!await _signInManager.UserManager.Users.AnyAsync())
            {
                return RedirectToAction(nameof(SetupController.Index), "Setup");
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Index", "Home");
            }

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginModel loginModel)
        {
            if (!await _signInManager.UserManager.Users.AnyAsync())
            {
                return RedirectToAction(nameof(SetupController.Index), "Setup");
            }

            var user = string.IsNullOrWhiteSpace(loginModel.UserName)
                ? null : await _signInManager.UserManager.FindByNameAsync(loginModel.UserName);
            if (string.IsNullOrWhiteSpace(loginModel.UserName) || string.IsNullOrWhiteSpace(loginModel.Password))
            {
                ModelState.AddModelError(string.Empty, "پاسورډ او یوزر نوم حتمي دي.");
                return View();
            }
            else if (user is null)
            {
                ModelState.AddModelError(string.Empty, "یوزر نوم یا پاسورډ غلط دی.");
                return View();
            }
            else if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "یوزر غیر فعال دی.");
                return View();
            }
            else
            {
                var result = await _signInManager.PasswordSignInAsync(loginModel.UserName, loginModel.Password, loginModel.RememberMe, lockoutOnFailure: false);
                if (!result.Succeeded)
                {
                    ModelState.AddModelError(string.Empty, "یوزر نوم یا پاسورډ غلط دی.");
                    return View();
                }

                TempData["ShowLoginSplash"] = true;

                await _dbContext.UserHistories.AddAsync(new UserHistory()
                {
                    CreatedByUserId = user.Id,
                    CreationDate = DateTime.UtcNow,
                    ModelName = "سیسټم ته ننوتل",
                    Details = "یوزر سیسټم ته داخل سو."
                });
                await _dbContext.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            }
        }

        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("PasswordRecovery")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel request)
        {
            Response.Cookies.Delete(RecoveryCookie, RecoveryCookieOptions());
            if (!ModelState.IsValid)
            {
                return View();
            }

            var userManager = _signInManager.UserManager;
            var user = await userManager.FindByNameAsync(request.UserName.Trim());
            if (user == null || !user.IsActive || !recoveryCodes.Verify(user, request.RecoveryCode))
            {
                ModelState.AddModelError(string.Empty, "یوزر نوم یا د بېرته ترلاسه کولو کوډ غلط دی.");
                return View();
            }

            var grant = new RecoveryGrant(user.Id, await userManager.GeneratePasswordResetTokenAsync(user));
            var options = RecoveryCookieOptions();
            options.MaxAge = RecoveryLifetime;
            Response.Cookies.Append(RecoveryCookie, _recoveryProtector.Protect(JsonSerializer.Serialize(grant), RecoveryLifetime), options);
            return RedirectToAction(nameof(ResetPassword));
        }

        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ResetPassword()
        {
            var (user, _) = await GetRecoveryUser();
            return user == null ? RedirectToAction(nameof(ForgotPassword)) : View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel request)
        {
            var (user, token) = await GetRecoveryUser();
            if (user == null || token == null)
            {
                return RedirectToAction(nameof(ForgotPassword));
            }

            if (!ModelState.IsValid)
            {
                return View();
            }

            var result = await _signInManager.UserManager.ResetPasswordAsync(user, token, request.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
                return View();
            }

            Response.Cookies.Delete(RecoveryCookie, RecoveryCookieOptions());
            await _signInManager.SignOutAsync();
            TempData["PasswordResetSuccess"] = "پټ نوم په بریالیتوب سره بدل سو.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(User User, string Token)> GetRecoveryUser()
        {
            if (!Request.Cookies.TryGetValue(RecoveryCookie, out var cookie))
            {
                return (null, null);
            }

            RecoveryGrant grant;
            try
            {
                grant = JsonSerializer.Deserialize<RecoveryGrant>(_recoveryProtector.Unprotect(cookie));
            }
            catch (CryptographicException)
            {
                return (null, null);
            }

            var userManager = _signInManager.UserManager;
            var user = grant == null ? null : await userManager.FindByIdAsync(grant.UserId);
            if (user == null || !user.IsActive || !await userManager.VerifyUserTokenAsync(
                user, userManager.Options.Tokens.PasswordResetTokenProvider, UserManager<User>.ResetPasswordTokenPurpose, grant.Token))
            {
                return (null, null);
            }

            return (user, grant.Token);
        }

        private CookieOptions RecoveryCookieOptions()
        {
            return new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Path = Url.Action(nameof(ResetPassword))
            };
        }

        [Authorize]
        public IActionResult Profile()
        {
            return View();
        }

        [Authorize]
        public IActionResult UserActivityHistory()
        {
            return View();
        }

        [Authorize(Roles = "Administrator")]
        public IActionResult Users()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Index));
        }
    }
}
