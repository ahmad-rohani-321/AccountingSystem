using System.ComponentModel.DataAnnotations;

namespace AccountingSystem.ViewModels;

public class CompanyInformationViewModel
{
    [Required(ErrorMessage = "د شرکت نوم اړین دی.")]
    [StringLength(200, ErrorMessage = "د شرکت نوم تر ۲۰۰ تورو پورې ولیکئ.")]
    public string Name { get; set; }

    [StringLength(500, ErrorMessage = "پته تر ۵۰۰ تورو پورې ولیکئ.")]
    public string Address { get; set; }

    [StringLength(40, ErrorMessage = "لومړۍ شمېره تر ۴۰ تورو پورې ولیکئ.")]
    public string FirstPhone { get; set; }

    [StringLength(40, ErrorMessage = "دوهمه شمېره تر ۴۰ تورو پورې ولیکئ.")]
    public string SecondPhone { get; set; }

    [EmailAddress(ErrorMessage = "صحیح ایمېل ولیکئ.")]
    [StringLength(254, ErrorMessage = "ایمېل تر ۲۵۴ تورو پورې ولیکئ.")]
    public string Email { get; set; }

    public string Logo { get; set; }
    public bool RemoveLogo { get; set; }
}
