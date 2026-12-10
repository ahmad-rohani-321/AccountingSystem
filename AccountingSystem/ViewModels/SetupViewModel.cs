using System.ComponentModel.DataAnnotations;

namespace AccountingSystem.ViewModels;

public class SetupViewModel
{
    [Required, StringLength(100)]
    public string FirstName { get; set; }

    [Required, StringLength(100)]
    public string LastName { get; set; }

    [Required, StringLength(100)]
    public string UserName { get; set; }

    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; }

    [Required, DataType(DataType.Password), StringLength(128)]
    public string Password { get; set; }

    [Required, DataType(DataType.Password), Compare(nameof(Password))]
    public string ConfirmPassword { get; set; }

    [Required, RegularExpression("[0-9]{6,10}", ErrorMessage = "د بېرته ترلاسه کولو کوډ باید له ۶ څخه تر ۱۰ پورې عددونه ولري.")]
    public string RecoveryCode { get; set; }

    [Required]
    public CompanyInformationViewModel Company { get; set; } = new();
}