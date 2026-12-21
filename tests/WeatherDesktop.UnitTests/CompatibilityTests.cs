using System;
using System.Drawing;
using System.Reflection;
using WeatherDesktop;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class CompatibilityTests
    {
        [Fact]
        public void LegacyMainAppType_RetainsPublicConstructionAndDisposalContract()
        {
            Assert.Equal("WeatherDesktop", typeof(MainApp).Namespace);
            Assert.NotNull(typeof(MainApp).GetConstructor(Type.EmptyTypes));
            Assert.True(typeof(IDisposable).IsAssignableFrom(typeof(MainApp)));
            Assert.NotNull(typeof(MainApp).GetMethod("ThemeOptions", Type.EmptyTypes));
            Assert.NotNull(typeof(MainApp).GetMethod("Main", BindingFlags.Public | BindingFlags.Static));
        }

        [Fact]
        public void ApplicationEntryPoint_IsTheSeparateStaStartupProgram()
        {
            var entryPoint = typeof(MainApp).Assembly.EntryPoint;

            Assert.NotNull(entryPoint);
            Assert.Equal("WeatherDesktop.App.Program", entryPoint.DeclaringType.FullName);
            Assert.NotNull(entryPoint.GetCustomAttribute<STAThreadAttribute>());
        }

        [Fact]
        public void BuiltApplicationExecutable_ContainsItsAssociatedIcon()
        {
            using (var icon = Icon.ExtractAssociatedIcon(typeof(MainApp).Assembly.Location))
            {
                Assert.NotNull(icon);
                Assert.True(icon.Width > 0);
                Assert.True(icon.Height > 0);
            }
        }
    }
}
