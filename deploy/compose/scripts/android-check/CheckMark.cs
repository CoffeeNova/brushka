using System.Security.Cryptography;

internal static class CheckMark
{
    public static string New() => $"brushka-check-{RandomNumberGenerator.GetHexString(16, lowercase: true)}";
}
