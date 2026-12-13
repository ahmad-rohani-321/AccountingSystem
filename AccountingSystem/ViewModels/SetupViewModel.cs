using System.ComponentModel.DataAnnotations;

namespace AccountingSystem.ViewModels;

public class SetupViewModel
{
    [Required(ErrorMessage = "نوم ولیکئ.")]
    [StringLength(100, ErrorMessage = "نوم تر ۱۰۰ تورو اوږد نه شي کېدای.")]
    public string FirstName { get; set; }

    [Required(ErrorMessage = "تخلص ولیکئ.")]
    [StringLength(100, ErrorMessage = "تخلص تر ۱۰۰ تورو اوږد نه شي کېدای.")]
    public string LastName { get; set; }

    [Required(ErrorMessage = "یوزر نوم ولیکئ.")]
    [StringLength(100, ErrorMessage = "یوزر نوم تر ۱۰۰ تورو اوږد نه شي کېدای.")]
    public string UserName { get; set; }

    [Required(ErrorMessage = "د مدیر ایمېل ولیکئ.")]
    [EmailAddress(ErrorMessage = "د مدیر سم ایمېل ولیکئ.")]
    [StringLength(254, ErrorMessage = "ایمېل تر ۲۵۴ تورو اوږد نه شي کېدای.")]
    public string Email { get; set; }

    [Required(ErrorMessage = "پټ نوم ولیکئ.")]
    [DataType(DataType.Password)]
    [StringLength(128, ErrorMessage = "پټ نوم تر ۱۲۸ تورو اوږد نه شي کېدای.")]
    public string Password { get; set; }

    [Required(ErrorMessage = "پټ نوم بیا ولیکئ.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "پټ نومونه سره برابر نه دي.")]
    public string ConfirmPassword { get; set; }

    [Required(ErrorMessage = "د بېرته ترلاسه کولو کوډ ولیکئ.")]
    [RegularExpression("[0-9]{6,10}", ErrorMessage = "د بېرته ترلاسه کولو کوډ باید له ۶ څخه تر ۱۰ پورې عددونه ولري.")]
    public string RecoveryCode { get; set; }

    [Required(ErrorMessage = "د شرکت معلومات ولیکئ.")]
    public CompanyInformationViewModel Company { get; set; } = new();
}
