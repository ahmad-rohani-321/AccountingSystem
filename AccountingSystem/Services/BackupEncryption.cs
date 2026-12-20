using System.Security.Cryptography;

namespace AccountingSystem.Services;

internal static class BackupEncryption
{
    private static readonly byte[] Magic = "ASBACK01"u8.ToArray();
    private const int SaltSize = 16;
    private const int IvSize = 16;
    private const int TagSize = 32;
    private const int HeaderSize = 8 + SaltSize + IvSize;

    public static Stream Encrypt(Stream input, string password)
    {
        var output = new FileStream(Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".asbackup"),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose);
        try
        {
            var header = new byte[HeaderSize];
            Magic.CopyTo(header, 0);
            RandomNumberGenerator.Fill(header.AsSpan(Magic.Length));
            var key = DeriveKey(password, header);
            try
            {
                output.Write(header);
                using var aes = CreateCipher(key, header);
                using (var encrypted = new CryptoStream(output, aes.CreateEncryptor(), CryptoStreamMode.Write, leaveOpen: true))
                {
                    input.CopyTo(encrypted);
                }
                var length = output.Length;
                output.Position = 0;
                var tag = ComputeTag(output, length, key);
                output.Position = length;
                output.Write(tag);
                output.Position = 0;
                return output;
            }
            finally
            {
                CryptographicOperations.ZeroMemory(key);
            }
        }
        catch
        {
            output.Dispose();
            throw;
        }
    }

    public static async Task DecryptAsync(Stream input, Stream output, string password, CancellationToken cancellationToken)
    {
        if (input.Length < HeaderSize + 16 + TagSize || (input.Length - HeaderSize - TagSize) % 16 != 0)
        {
            throw new InvalidDataException();
        }
        var header = new byte[HeaderSize];
        await input.ReadExactlyAsync(header, cancellationToken);
        if (!header.AsSpan(0, Magic.Length).SequenceEqual(Magic))
        {
            throw new InvalidDataException();
        }

        var key = DeriveKey(password, header);
        try
        {
            var authenticatedLength = input.Length - TagSize;
            input.Position = 0;
            var tag = ComputeTag(input, authenticatedLength, key);
            var expected = new byte[TagSize];
            await input.ReadExactlyAsync(expected, cancellationToken);
            if (!CryptographicOperations.FixedTimeEquals(tag, expected))
            {
                throw new CryptographicException();
            }

            input.Position = HeaderSize;
            using var aes = CreateCipher(key, header);
            using var decryptor = aes.CreateDecryptor();
            using var decrypted = new CryptoStream(output, decryptor, CryptoStreamMode.Write, leaveOpen: true);
            var buffer = new byte[65536];
            var remaining = authenticatedLength - HeaderSize;
            while (remaining > 0)
            {
                var count = (int)Math.Min(remaining, buffer.Length);
                await input.ReadExactlyAsync(buffer.AsMemory(0, count), cancellationToken);
                await decrypted.WriteAsync(buffer.AsMemory(0, count), cancellationToken);
                remaining -= count;
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static byte[] DeriveKey(string password, byte[] header)
    {
        return Rfc2898DeriveBytes.Pbkdf2(password, header.AsSpan(Magic.Length, SaltSize), 600000, HashAlgorithmName.SHA256, 64);
    }

    private static Aes CreateCipher(byte[] key, byte[] header)
    {
        var aes = Aes.Create();
        aes.Key = key[..32];
        aes.IV = header[(Magic.Length + SaltSize)..];
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;
        return aes;
    }

    private static byte[] ComputeTag(Stream stream, long remaining, byte[] key)
    {
        using var hmac = IncrementalHash.CreateHMAC(HashAlgorithmName.SHA256, key.AsSpan(32));
        var buffer = new byte[65536];
        while (remaining > 0)
        {
            var count = (int)Math.Min(remaining, buffer.Length);
            stream.ReadExactly(buffer.AsSpan(0, count));
            hmac.AppendData(buffer, 0, count);
            remaining -= count;
        }
        return hmac.GetHashAndReset();
    }
}
