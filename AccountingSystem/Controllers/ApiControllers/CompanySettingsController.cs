using AccountingSystem.Data;
using AccountingSystem.Models.Identity;
using AccountingSystem.ViewModels;
using AccountingSystem.Models.Settings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AccountingSystem.Controllers.ApiControllers;

[Authorize(Roles = SystemRoles.Administrator)]
[Route("api/[controller]")]
[ApiController]
public class CompanySettingsController(ApplicationDbContext context) : ControllerBase
{
    private const int MaxLogoSize = 1024 * 1024;
    private readonly ApplicationDbContext _context = context;

    [HttpGet("GetCompanyInformation")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult> GetCompanyInformation(CancellationToken cancellationToken)
    {
        var information = await _context.Settings.AsNoTracking()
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

        return Ok(information ?? new CompanyInformationViewModel());
    }

    [HttpPut("SaveCompanyInformation")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult> SaveCompanyInformation(CompanyInformationViewModel request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Address))
        {
            return BadRequest("د شرکت پته اړینه ده.");
        }

        if (string.IsNullOrWhiteSpace(request.FirstPhone))
        {
            return BadRequest("د شرکت لومړۍ د اړیکې شمېره اړینه ده.");
        }

        if (request.RemoveLogo)
        {
            return BadRequest("د شرکت لوګو اړین دی.");
        }

        if (request.Logo != null && !IsValidLogo(request.Logo))
        {
            return BadRequest("د لوګو لپاره تر ۱ مېګابایټ پورې PNG یا JPEG انځور انتخاب کړئ.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
        var information = await _context.Settings.OrderBy(x => x.ID).FirstOrDefaultAsync(cancellationToken);
        var logo = request.Logo ?? information?.Logo;
        if (string.IsNullOrWhiteSpace(logo) || !IsValidLogo(logo))
        {
            return BadRequest("د شرکت لوګو اړین دی. د PNG یا JPEG انځور انتخاب کړئ.");
        }

        if (information == null)
        {
            information = new CompanyInformation()
            {
                CreatedByUserId = userId,
                CreationDate = DateTime.Now
            };
            _context.Settings.Add(information);
        }

        information.Name = request.Name.Trim();
        information.Address = request.Address.Trim();
        information.FirstPhone = request.FirstPhone.Trim();
        information.SecondPhone = request.SecondPhone?.Trim();
        information.Email = request.Email?.Trim();
        information.Logo = logo;

        await _context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok();
    }

    private static bool IsValidLogo(string logo)
    {
        const string pngPrefix = "data:image/png;base64,";
        const string jpegPrefix = "data:image/jpeg;base64,";
        var isPng = logo.StartsWith(pngPrefix, StringComparison.Ordinal);
        if (!isPng && !logo.StartsWith(jpegPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var prefix = isPng ? pngPrefix : jpegPrefix;
        var encoded = logo[prefix.Length..];
        if (encoded.Length > ((MaxLogoSize + 2) / 3) * 4)
        {
            return false;
        }

        try
        {
            var bytes = Convert.FromBase64String(encoded);
            return bytes.Length <= MaxLogoSize && (isPng
                ? bytes.AsSpan().StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })
                : bytes.AsSpan().StartsWith(new byte[] { 255, 216, 255 }));
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
