#nullable enable

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AccountingSystem.Models.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace AccountingSystem.Services;

public class RecoveryCodeService(IDataProtectionProvider dataProtectionProvider, IPasswordHasher<User> passwordHasher)
{
    private const string ProtectedPrefix = "protected:";
    private readonly IDataProtector _protector = dataProtectionProvider.CreateProtector("AccountingSystem.RecoveryCode");

    public string Protect(User user, string code)
    {
        return ProtectedPrefix + _protector.CreateProtector(user.Id).Protect(code);
    }

    public string? GetCode(User user)
    {
        if (string.IsNullOrEmpty(user.RecoveryCode))
        {
            return null;
        }

        if (user.RecoveryCode.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
        {
            try
            {
                return _protector.CreateProtector(user.Id).Unprotect(user.RecoveryCode[ProtectedPrefix.Length..]);
            }
            catch (CryptographicException)
            {
                return null;
            }
        }

        return Regex.IsMatch(user.RecoveryCode, @"\A[0-9]{6,10}\z") ? user.RecoveryCode : null;
    }

    public bool Verify(User user, string code)
    {
        var currentCode = GetCode(user);
        if (currentCode != null)
        {
            return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(currentCode), Encoding.UTF8.GetBytes(code));
        }

        if (string.IsNullOrEmpty(user.RecoveryCode) || user.RecoveryCode.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        try
        {
            return passwordHasher.VerifyHashedPassword(user, user.RecoveryCode, code) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
