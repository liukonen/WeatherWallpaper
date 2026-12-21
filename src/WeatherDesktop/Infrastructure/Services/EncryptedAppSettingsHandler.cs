using System;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.IO;
using YamlDotNet.Core;

namespace WeatherDesktop.Infrastructure.Services
{
    public static class EncryptedAppSettingsHandler
    {
        public static string Read(string Key) 
        {
            var entropy = new byte[0];
            var decryptedData = new byte[0];

            try
            {
                entropy = Encoding.Unicode.GetBytes(Key);
                var EncryptedString = AppSettingsHandler.Read(Key);
                decryptedData = ProtectedData.Unprotect(
                    Convert.FromBase64String(EncryptedString), 
                    entropy, 
                    DataProtectionScope.LocalMachine);
                return Encoding.Unicode.GetString(decryptedData);
            }
            catch (ArgumentNullException) { return string.Empty; }
            catch (FormatException) { return string.Empty; }
            catch (CryptographicException) { return string.Empty; }
            finally
            {
                Array.Clear(entropy, 0, entropy.Length);
                Array.Clear(decryptedData, 0, decryptedData.Length);
            }
        }

        public static void Write(string Key, string Value) 
        {
            try
            {
                var entropy = Encoding.Unicode.GetBytes(Key);
                var Encrypted = ProtectedData.Protect(
                    Encoding.Unicode.GetBytes(Value), 
                    entropy, 
                    DataProtectionScope.LocalMachine);
                AppSettingsHandler.Write(Key, Convert.ToBase64String(Encrypted));
            }
            catch (ArgumentException x) { ReportWriteError(x); }
            catch (CryptographicException x) { ReportWriteError(x); }
            catch (IOException x) { ReportWriteError(x); }
            catch (UnauthorizedAccessException x) { ReportWriteError(x); }
            catch (InvalidDataException x) { ReportWriteError(x); }
            catch (YamlException x) { ReportWriteError(x); }
        }

        private static void ReportWriteError(Exception exception)
        {
            MessageBox.Show(exception.Message, WeatherDesktop.Properties.SharedResources.EncrpytedErrorMessage);
            WeatherDesktop.Domain.Shared.ErrorHandler.LogException(exception);
        }

        public static void Remove(string Key) => AppSettingsHandler.Remove(Key);

        public static string LatLong 
        {
            get => Read("LatLong");
            set => Write("LatLong", value);
        }

        public static string zipcode
        {
            get => Read("zipcode");
            set => Write("zipcode", value);
        }

    }
}
