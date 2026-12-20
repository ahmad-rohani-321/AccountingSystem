using AccountingSystem.Data;
using AccountingSystem.Models.Identity;
using AccountingSystem.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AccountingSystem.Controllers.ApiControllers;

[Authorize(Roles = SystemRoles.Administrator)]
[Route("api/[controller]")]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DataBackupController(ApplicationBackupService backup, ApplicationDbContext context,
    UserManager<User> userManager, ILogger<DataBackupController> logger) : ControllerBase
{
    [HttpPost("Download")]
    [ExclusiveDataBackup]
    [ValidateAntiForgeryToken]
    public IActionResult Download([FromForm] string password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12 || password.Length > 128)
        {
            return BadRequest("د بیک‌اپ پټ نوم باید له ۱۲ څخه تر ۱۲۸ تورو پورې وي.");
        }
        try
        {
            return File(backup.CreateProtectedBackup(password), "application/octet-stream", $"AccountingSystem-backup-{DateTime.Now:yyyy-MM-dd-HHmmss}.asbackup");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            logger.LogError(ex, "Could not create an application backup.");
            return StatusCode(StatusCodes.Status500InternalServerError, "بیک‌اپ جوړ نه شو. بیا هڅه وکړئ.");
        }
    }

    [HttpPost("Restore")]
    [ExclusiveDataBackup]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ApplicationBackupService.MaxArchiveSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = ApplicationBackupService.MaxArchiveSize)]
    public async Task<IActionResult> Restore([FromForm] IFormFile file, [FromForm] string password, CancellationToken cancellationToken)
    {
        return await RestoreBackup(file, password, cancellationToken);
    }

    [AllowAnonymous]
    [HttpPost("RestoreSetup")]
    [ExclusiveDataBackup]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(ApplicationBackupService.MaxArchiveSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = ApplicationBackupService.MaxArchiveSize)]
    public async Task<IActionResult> RestoreSetup(CancellationToken cancellationToken)
    {
        if (await context.Users.AnyAsync(cancellationToken))
        {
            return StatusCode(StatusCodes.Status403Forbidden, "بیک‌اپ د تنظیماتو له پاڼې بېرته راوګرځوئ.");
        }
        if (!Request.HasFormContentType)
        {
            return BadRequest("د سیسټم خوندي بیک‌اپ فایل وټاکئ.");
        }

        var form = await Request.ReadFormAsync(cancellationToken);
        var file = form.Files.GetFile("file");
        if (!string.Equals(Path.GetExtension(file?.FileName), ".asbackup", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("د سیسټم خوندي بیک‌اپ فایل (.asbackup) وټاکئ.");
        }

        return await RestoreBackup(file, form["password"].ToString(), cancellationToken);
    }

    [HttpPost("Reset")]
    [ExclusiveDataBackup]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reset([FromForm] string password, CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        if (user == null || string.IsNullOrEmpty(password) || !await userManager.CheckPasswordAsync(user, password))
        {
            return BadRequest("د مدیر اوسنی پټ نوم ناسم دی.");
        }

        try
        {
            await backup.ResetAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException or InvalidDataException)
        {
            logger.LogError(ex, "Could not reset the application data.");
            return StatusCode(StatusCodes.Status500InternalServerError, "معلومات پاک نه شول. بیا هڅه وکړئ.");
        }

        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return Ok(new { Message = "ټول معلومات پاک شول.", RedirectUrl = Url.Action("Index", "Setup") });
    }

    private async Task<IActionResult> RestoreBackup(IFormFile file, string password, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file?.FileName)?.ToLowerInvariant();
        if (file == null || file.Length == 0 || file.Length > ApplicationBackupService.MaxArchiveSize ||
            extension is not (".asbackup" or ".zip"))
        {
            return BadRequest("د سیسټم د بیک‌اپ فایل وټاکئ. فایل باید تر ۵۱۲ مېګابایټ پورې وي.");
        }
        if (extension == ".asbackup" && (string.IsNullOrWhiteSpace(password) || password.Length > 128))
        {
            return BadRequest("د بیک‌اپ پټ نوم ولیکئ.");
        }

        try
        {
            await backup.RestoreAsync(file, extension == ".asbackup" ? password : null, cancellationToken);
        }
        catch (CryptographicException)
        {
            return BadRequest("د بیک‌اپ پټ نوم ناسم دی یا فایل خراب شوی دی.");
        }
        catch (InvalidDataException)
        {
            return BadRequest("د بیک‌اپ فایل خراب دی یا د سیسټم له دې نسخې سره برابر نه دی.");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode is 11 or 26)
        {
            return BadRequest("د بیک‌اپ ډیټابېس لوستل کېدای نه شي.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException)
        {
            logger.LogError(ex, "Could not restore the application backup.");
            return StatusCode(StatusCodes.Status500InternalServerError, "معلومات بېرته راګرځول نه شول.");
        }

        await HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        return Ok(new { Message = "معلومات په بریالیتوب سره بېرته راوګرځول شول. بیا ننوځئ.", RedirectUrl = Url.Action("Index", "Auth") });
    }
}
