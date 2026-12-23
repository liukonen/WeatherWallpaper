using System;
using System.Security.Cryptography;
using System.Text;

namespace WeatherWallpaper.Infrastructure.Services
{
    public sealed class DpapiProtector
    {
        public static string Protect(string value, string purpose)
        {
            var bytes = Encoding.UTF8.GetBytes(value ?? string.Empty);
            return "dpapi-v2:" + Convert.ToBase64String(ProtectedData.Protect(bytes, Entropy(purpose), DataProtectionScope.CurrentUser));
        }

        public static string Unprotect(string cipherText, string purpose)
        {
            var isV2 = cipherText.StartsWith("dpapi-v2:", StringComparison.Ordinal);
            var encoded = isV2 ? cipherText.Substring(9) : cipherText;
            var scope = isV2 ? DataProtectionScope.CurrentUser : DataProtectionScope.LocalMachine;
            var entropy = isV2 ? Entropy(purpose) : Encoding.Unicode.GetBytes(purpose);
            var bytes = ProtectedData.Unprotect(Convert.FromBase64String(encoded), entropy, scope);
            return isV2 ? Encoding.UTF8.GetString(bytes) : Encoding.Unicode.GetString(bytes);
        }

        private static byte[] Entropy(string purpose) => Encoding.UTF8.GetBytes("WeatherWallpaper/UserSettings/v2/" + purpose);
    }
}
