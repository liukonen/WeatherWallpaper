using System;
using System.Windows.Forms;

namespace WeatherDesktop.Domain.Shared
{
    using WeatherDesktop.Infrastructure.Services;

    public static class ZipcodeHandler
    {

        public static MenuItem ZipMenuItem
        {
            get => new MenuItem(WeatherDesktop.Properties.SharedResources.ZipCodeMenuItem, ChangeZipClick);
        }

        public static void ChangeZipClick(object sender, EventArgs e) => GetZip();
        

        /// <summary>
        /// Opens a dialog box, saves zip and returns value. if cancel, closes app gracefully... will retry if not a number
        /// </summary>
        /// <returns></returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Microsoft.Design", "CA1024:UsePropertiesWhereAppropriate")]
        public static string GetZip()
        {
            while (true)
            {
                var zip = InputHandler.InputBox(
                    WeatherDesktop.Properties.SharedResources.ZipCodeHandlerMessage,
                    WeatherDesktop.Properties.SharedResources.ZipCodeHandlerTitle,
                    EncryptedAppSettingsHandler.zipcode);

                if (string.IsNullOrWhiteSpace(zip))
                {
                    if (MessageBox.Show(WeatherDesktop.Properties.SharedResources.ZipCodeErrorMessage,
                        WeatherDesktop.Properties.SharedResources.ZipCodeErrorTitle,
                        MessageBoxButtons.RetryCancel,
                        MessageBoxIcon.Error) == DialogResult.Cancel)
                        return string.Empty;
                    continue;
                }

                if (!IsValidZipCode(zip))
                {
                    MessageBox.Show("Enter a valid five-digit US ZIP code.",
                        WeatherDesktop.Properties.SharedResources.ZipCodeErrorTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    continue;
                }

                EncryptedAppSettingsHandler.zipcode = zip;
                return zip;
            }
        }

        internal static bool IsValidZipCode(string zip)
        {
            if (zip == null || zip.Length != 5) return false;

            for (var index = 0; index < zip.Length; index++)
            {
                if (zip[index] < '0' || zip[index] > '9') return false;
            }

            return true;
        }

        public static string Rawzip
        {
            get => EncryptedAppSettingsHandler.zipcode;
            set => EncryptedAppSettingsHandler.zipcode = value;
        } 

        public static string TryGetZip()
            => (string.IsNullOrWhiteSpace(EncryptedAppSettingsHandler.zipcode)) ? GetZip(): EncryptedAppSettingsHandler.zipcode;   
    }
}
