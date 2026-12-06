using System.ComponentModel.DataAnnotations;

namespace AccountingSystem.ViewModels;

public class ProfileUpdateViewModel
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string UserName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PhoneNumber { get; set; } = default!;
    public IFormFile ImageFile { get; set; }

    [RegularExpression(ForgotPasswordViewModel.RecoveryCodePattern, ErrorMessage = ForgotPasswordViewModel.RecoveryCodeError)]
    [DisplayFormat(ConvertEmptyStringToNull = false)]
    public string RecoveryCode { get; set; }
}

public class ChangePasswordViewModel
{
    public string CurrentPassword { get; set; } = default!;
    public string NewPassword { get; set; } = default!;
    public string ConfirmPassword { get; set; } = default!;
}

public class UserUpdateViewModel : ProfileUpdateViewModel
{
    public string Id { get; set; } = default!;
    public string Role { get; set; } = default!;
}

public class CreateUserViewModel
{
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string UserName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string Password { get; set; } = default!;

    [Required(ErrorMessage = ForgotPasswordViewModel.RecoveryCodeError)]
    [RegularExpression(ForgotPasswordViewModel.RecoveryCodePattern, ErrorMessage = ForgotPasswordViewModel.RecoveryCodeError)]
    public string RecoveryCode { get; set; } = default!;
    public string Role { get; set; } = default!;
}
