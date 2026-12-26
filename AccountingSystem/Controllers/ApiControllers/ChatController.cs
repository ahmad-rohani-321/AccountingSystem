using System.Security.Claims;
using System.Text.RegularExpressions;
using AccountingSystem.Data;
using AccountingSystem.Models;
using AccountingSystem.Models.Identity;
using AccountingSystem.Models.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AccountingSystem.Controllers.ApiControllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ChatController(ApplicationDbContext context) : ControllerBase
{
    private const int PageSize = 40;
    private const int MaxImageSize = 5 * 1024 * 1024;
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool IsAdministrator => User.IsInRole(SystemRoles.Administrator);

    [HttpGet("Conversations")]
    public async Task<IActionResult> Conversations(CancellationToken cancellationToken)
    {
        var user = CurrentUserId;
        var contacts = await context.Users.AsNoTracking().Where(x => x.IsActive && x.Id != user)
            .OrderBy(x => x.FirstName).ThenBy(x => x.LastName)
            .Select(x => new { x.Id, Name = x.FirstName + " " + x.LastName })
            .ToListAsync(cancellationToken);
        var pairs = await VisibleMessages().Where(x => x.CreatedByUserId != null && x.ToUser != null)
            .Select(x => new
            {
                From = x.CreatedByUserId, To = x.ToUser,
                FromName = x.CreatedByUser.FirstName + " " + x.CreatedByUser.LastName,
                ToName = x.User.FirstName + " " + x.User.LastName
            }).Distinct().ToListAsync(cancellationToken);
        var unreadBySender = await context.MessageDetails
            .Where(x => !x.IsRead && x.Message.ToUser == user && x.Message.CreatedByUserId != null &&
                x.Message.CreatedByUserId != user)
            .GroupBy(x => x.Message.CreatedByUserId)
            .Select(group => new { Sender = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.Sender, x => x.Count, cancellationToken);

        return Ok(new
        {
            Contacts = contacts,
            Conversations = pairs.GroupBy(x => string.CompareOrdinal(x.From, x.To) <= 0 ? (x.From, x.To) : (x.To, x.From))
                .Select(group =>
                {
                    var pair = group.First();
                    var mine = pair.From == user || pair.To == user;
                    var other = pair.To == user ? pair.From : pair.To;
                    return new
                    {
                        First = mine ? user : pair.From,
                        Second = other,
                        Label = mine ? (pair.From == user ? pair.ToName : pair.FromName) : pair.FromName + " / " + pair.ToName,
                        CanSend = mine && contacts.Any(x => x.Id == other),
                        UnreadCount = mine ? unreadBySender.GetValueOrDefault(other) : 0
                    };
                }),
            CurrentUser = user
        });
    }

    [HttpGet("Messages")]
    public async Task<IActionResult> Messages(string first, string second, int? before, int? after, CancellationToken cancellationToken)
    {
        if (!IsAdministrator && first != CurrentUserId && second != CurrentUserId)
        {
            return Forbid();
        }
        var query = context.MessageDetails.AsNoTracking().Where(x =>
            (x.Message.CreatedByUserId == first && x.Message.ToUser == second) ||
            (x.Message.CreatedByUserId == second && x.Message.ToUser == first));
        if (before.HasValue)
        {
            query = query.Where(x => x.ID < before.Value);
        }
        if (after.HasValue)
        {
            query = query.Where(x => x.ID > after.Value);
        }
        query = after.HasValue ? query.OrderBy(x => x.ID) : query.OrderByDescending(x => x.ID);
        var messages = await query.Take(PageSize + 1).Select(x => new
        {
            Id = x.ID, Sender = x.Message.CreatedByUserId, SenderName = x.Message.CreatedByUser.FirstName + " " + x.Message.CreatedByUser.LastName,
            SentAt = x.CreationDate, Type = x.MessageType,
            Text = x.MessageType == MessageTypes.Text ? x.MessageText : null
        }).ToListAsync(cancellationToken);
        return Ok(new { Messages = messages.Take(PageSize).OrderBy(x => x.Id), More = messages.Count > PageSize });
    }

    [HttpGet("UnreadCount")]
    public async Task<IActionResult> UnreadCount(CancellationToken cancellationToken)
    {
        var user = CurrentUserId;
        var count = await context.MessageDetails.CountAsync(x => !x.IsRead &&
            x.Message.ToUser == user && x.Message.CreatedByUserId != user, cancellationToken);
        return Ok(new { Count = count });
    }

    [HttpPost("MarkRead")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead([FromForm] string sender, [FromForm] int throughId, CancellationToken cancellationToken)
    {
        var user = CurrentUserId;
        if (string.IsNullOrWhiteSpace(sender) || sender == user || throughId <= 0)
        {
            return BadRequest("د خبرو کارن وټاکئ.");
        }

        await context.MessageDetails.Where(x => !x.IsRead && x.ID <= throughId &&
            x.Message.ToUser == user && x.Message.CreatedByUserId == sender)
            .ExecuteUpdateAsync(update => update.SetProperty(x => x.IsRead, true), cancellationToken);
        return Ok();
    }

    [HttpDelete("Messages/{id:int}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMessage(int id, CancellationToken cancellationToken)
    {
        var sender = CurrentUserId;
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var details = context.MessageDetails.Where(x => x.ID == id && x.Message.CreatedByUserId == sender);
        var messageId = await details.Select(x => x.MessageId).SingleOrDefaultAsync(cancellationToken);
        if (messageId == null)
        {
            return NotFound("پیغام ونه موندل شو.");
        }

        await details.ExecuteDeleteAsync(cancellationToken);
        await context.Messages.Where(x => x.ID == messageId && !context.MessageDetails.Any(detail => detail.MessageId == x.ID))
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("Image/{id:int}")]
    public async Task<IActionResult> Image(int id, CancellationToken cancellationToken)
    {
        var visible = VisibleMessages();
        var image = await context.MessageDetails.AsNoTracking()
            .Where(x => x.ID == id && x.MessageType == MessageTypes.Image && visible.Any(m => m.ID == x.MessageId))
            .Select(x => x.MessageText).FirstOrDefaultAsync(cancellationToken);
        var separator = image?.IndexOf(';') ?? -1;
        if (separator < 0)
        {
            return NotFound();
        }

        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(Convert.FromBase64String(image[(separator + 1)..]), image[..separator]);
    }

    [HttpPost("Send")]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxImageSize + 65536)]
    public async Task<IActionResult> Send([FromForm] string recipient, [FromForm] string[] recipients, [FromForm] string text, [FromForm] IFormFile image,
        CancellationToken cancellationToken)
    {
        var sender = CurrentUserId;
        var targets = recipients?.Length > 0 ? recipients.Distinct().ToArray() : new[] { recipient };
        if (targets.Length > 20)
        {
            return BadRequest("تر ۲۰ پورې ترلاسه کوونکي وټاکئ.");
        }
        if (targets.Any(x => string.IsNullOrWhiteSpace(x) || x == sender) ||
            await context.Users.CountAsync(x => targets.Contains(x.Id) && x.IsActive, cancellationToken) != targets.Length)
        {
            return BadRequest("فعال ترلاسه کوونکي وټاکئ.");
        }
        text = text?.Trim();
        var hasText = !string.IsNullOrEmpty(text);
        if (hasText == (image != null) || text?.Length > 4000)
        {
            return BadRequest("یو متن یا یو انځور واستوئ.");
        }

        var type = MessageTypes.Text;
        if (image != null)
        {
            var mime = image.ContentType?.ToLowerInvariant() ?? "";
            if (image.Length <= 0 || image.Length > MaxImageSize || !Regex.IsMatch(mime, @"\Aimage/[a-z0-9][a-z0-9.+-]{0,63}\z"))
            {
                return BadRequest("تر ۵ مېګابایټ پورې انځور وټاکئ.");
            }
            using var bytes = new MemoryStream();
            await image.CopyToAsync(bytes, cancellationToken);
            text = mime + ";" + Convert.ToBase64String(bytes.GetBuffer(), 0, (int)bytes.Length);
            type = MessageTypes.Image;
        }

        var now = DateTime.UtcNow;
        context.MessageDetails.AddRange(targets.Select(target => new MessageDetails
        {
            Message = new Messages { CreatedByUserId = sender, ToUser = target, CreationDate = now },
            CreatedByUserId = sender, CreationDate = now, MessageType = type, MessageText = text
        }));
        await context.SaveChangesAsync(cancellationToken);
        return Ok();
    }

    private IQueryable<Messages> VisibleMessages()
    {
        var user = CurrentUserId;
        return IsAdministrator ? context.Messages : context.Messages.Where(x => x.CreatedByUserId == user || x.ToUser == user);
    }
}
