using AccountingSystem.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace AccountingSystem.Controllers
{
    public class BrandingController(ApplicationDbContext context) : Controller
    {
        internal static Task<string> GetLogoAsync(ApplicationDbContext context, CancellationToken cancellationToken)
        {
            return context.Settings.AsNoTracking().OrderBy(x => x.ID)
                .Select(x => x.Logo).FirstOrDefaultAsync(cancellationToken);
        }

        public static string GetLogoVersion(string logo)
        {
            return string.IsNullOrEmpty(logo) ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(logo)));
        }

        [AllowAnonymous]
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Logo(CancellationToken cancellationToken)
        {
            var logo = await GetLogoAsync(context, cancellationToken);
            if (string.IsNullOrEmpty(logo))
            {
                return LocalRedirect("~/MainIcon.ico");
            }

            var separator = logo.IndexOf(',');
            var contentType = separator < 0 ? null : logo[..separator] switch
            {
                "data:image/png;base64" => "image/png",
                "data:image/jpeg;base64" => "image/jpeg",
                _ => null
            };
            if (contentType == null)
            {
                return LocalRedirect("~/MainIcon.ico");
            }

            try
            {
                return File(Convert.FromBase64String(logo[(separator + 1)..]), contentType);
            }
            catch (FormatException)
            {
                return LocalRedirect("~/MainIcon.ico");
            }
        }
    }
}
