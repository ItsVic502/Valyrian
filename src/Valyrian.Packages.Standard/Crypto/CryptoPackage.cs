using System.Security.Cryptography;
using System.Text;
using Valyrian.Runtime.Modules;

namespace Valyrian.Packages;

[ValyrianModule("Crypto", Description = "Hashes and secure random values")]
public static class CryptoPackage
{
    public static string Uuid() => Guid.NewGuid().ToString();

    public static string Sha256(string input) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    public static string Sha512(string input) => Convert.ToHexString(SHA512.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();
    public static string Md5(string input) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(input))).ToLowerInvariant();

    public static string RandomHex(int byteCount)
    {
        if (byteCount < 1) throw new ArgumentOutOfRangeException(nameof(byteCount));
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(byteCount)).ToLowerInvariant();
    }
}
