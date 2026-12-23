using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;

namespace WeatherWallpaper.Infrastructure.Themes
{
    public static class ThemeImageValidator
    {
        public const int MaximumDimension = 16384;
        public const long MaximumPixels = 100_000_000;

        public static void Validate(string imagePath)
        {
            try
            {
                using (var image = Image.FromFile(imagePath, useEmbeddedColorManagement: false))
                {
                    if (image.Width <= 0 || image.Height <= 0 || image.Width > MaximumDimension || image.Height > MaximumDimension ||
                        (long)image.Width * image.Height > MaximumPixels)
                        throw new InvalidDataException("Theme image dimensions exceed the supported limits.");
                }
            }
            catch (OutOfMemoryException exception)
            {
                throw new InvalidDataException("Theme asset is not a decodable image.", exception);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidDataException("Theme asset is not a decodable image.", exception);
            }
            catch (ExternalException exception)
            {
                throw new InvalidDataException("Theme asset is not a decodable image.", exception);
            }
        }
    }
}
