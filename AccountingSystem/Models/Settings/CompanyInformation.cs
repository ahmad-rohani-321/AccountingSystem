using System;
using AccountingSystem.Models;

namespace AccountingSystem.Models.Settings;

public class CompanyInformation : BaseEntity
{
    public string Name { get; set; }
    public string Address { get; set; }
    public string FirstPhone { get; set; }
    public string SecondPhone { get; set; }
    public string Email { get; set; }
    public string Logo { get; set; }

}
