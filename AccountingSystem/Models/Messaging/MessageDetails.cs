using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace AccountingSystem.Models.Messaging;

public class MessageDetails : BaseEntity
{
    public int? MessageId { get; set; }

    [ForeignKey(nameof(MessageId))]
    public Messages Message { get; set; }
    public string MessageText { get; set; }
    public bool IsRead { get; set; }
    public MessageTypes MessageType { get; set; }
}
