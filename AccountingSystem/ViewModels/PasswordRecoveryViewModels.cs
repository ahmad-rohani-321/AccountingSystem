using System.ComponentModel.DataAnnotations;

namespace AccountingSystem.ViewModels;

public class ForgotPasswordViewModel
{
    public const string RecoveryCodePattern = "[0-9]{6,10}";
    public const string RecoveryCodeError = "د بېرته ترلاسه کولو کوډ باید له ۶ څخه تر ۱۰ پورې عددونه ولري.";

    [Required(ErrorMessage = "یوزر نوم اړین دی.")]
    public string UserName { get; set; } = default!;

    [Required(ErrorMessage = RecoveryCodeError)]
    [RegularExpression(RecoveryCodePattern, ErrorMessage = RecoveryCodeError)]
    public string RecoveryCode { get; set; } = default!;
}

public class ResetPasswordViewModel
{
    [Required(ErrorMessage = "نوی پټ نوم اړین دی.")]
    public string NewPassword { get; set; } = default!;

    [Required(ErrorMessage = "د پټ نوم تکرار اړین دی.")]
    [Compare(nameof(NewPassword), ErrorMessage = "پټ نومونه سره برابر نه دي.")]
    public string ConfirmPassword { get; set; } = default!;
}
