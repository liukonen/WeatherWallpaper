using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using WeatherDesktop.Domain.Shared;
using Xunit;

namespace WeatherDesktop.UnitTests
{
    public class ExtensionsTests
    {
        [Fact]
        public void BitArrayConversions_RoundTripIntegerBits()
        {
            Assert.Equal(13, 13.ToBitArray().ToInt());
            Assert.Equal(0, 0.ToBitArray().ToInt());
        }

        [Fact]
        public void CompileDebug_FormatsEveryDictionaryEntry()
        {
            var values = new Dictionary<string, string>
            {
                ["first"] = "one",
                ["second"] = "two"
            };

            var result = values.CompileDebug();

            Assert.Contains("first: one", result);
            Assert.Contains("second: two", result);
        }

        [Fact]
        public void Between_UsesExclusiveBounds()
        {
            var lower = TimeSpan.FromHours(8);
            var middle = TimeSpan.FromHours(12);
            var upper = TimeSpan.FromHours(18);

            Assert.True(middle.Between(lower, upper));
            Assert.False(lower.Between(lower, upper));
            Assert.False(upper.Between(lower, upper));
            Assert.False(TimeSpan.FromHours(7).Between(lower, upper));
            Assert.False(TimeSpan.FromHours(19).Between(lower, upper));
        }

        [Fact]
        public void NextEvent_ReturnsTheNextOccurrenceOfTheTime()
        {
            var occurrence = TimeSpan.FromHours(23);
            var expectedDate = DateTime.Now.TimeOfDay < occurrence
                ? DateTime.Today
                : DateTime.Today.AddDays(1);
            var nextEvent = occurrence.NextEvent();
            Assert.Equal(occurrence, nextEvent.TimeOfDay);
            Assert.Equal(expectedDate, nextEvent.Date);

            var midnightEvent = TimeSpan.Zero.NextEvent();
            Assert.Equal(TimeSpan.Zero, midnightEvent.TimeOfDay);
            Assert.Equal(DateTime.Today.AddDays(1), midnightEvent.Date);
        }

        [Fact]
        public void SetRange_ChangesRequestedBitsAndReturnsTheOriginalArray()
        {
            var bits = new BitArray(5);

            var result = bits.SetRange(new[] { 1, 3 }, true);

            Assert.Same(bits, result);
            Assert.Equal(new[] { 1, 3 }, bits.SelectedIndexs().ToArray());
            bits.SetRange(new[] { 1 }, false);
            Assert.Equal(new[] { 3 }, bits.SelectedIndexs().ToArray());
        }

        [Fact]
        public void AddOrUpdate_AddsMissingKeysAndReplacesExistingKeys()
        {
            var values = new Dictionary<string, int>();

            values.AddOrUpdate("answer", 41);
            values.AddOrUpdate("answer", 42);

            Assert.Single(values);
            Assert.Equal(42, values["answer"]);
        }
    }
}
