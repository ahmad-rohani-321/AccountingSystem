using System;
using System.ComponentModel.DataAnnotations.Schema;
using AccountingSystem.Models.Identity;

namespace AccountingSystem.Models.Messaging;

public class Messages : BaseEntity
{
    public string ToUser { get; set; }
    [ForeignKey(nameof(ToUser))]
    public User User { get; set; }
}