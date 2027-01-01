using System;

using Xunit;

using Manager.UI;

namespace Manager.Tests
{
    public class NumericFieldValueTests
    {
        [Theory]
        [InlineData(300, (byte)255)]
        [InlineData(-5, (byte)0)]
        [InlineData(-5, -5)]
        [InlineData(-5, (ulong)0)]
        [InlineData(40000, short.MaxValue)]
        [InlineData(3, 3f)]
        [InlineData(3, 3d)]
        public void ConvertClamped_StaysInTheRangeOfTheType(int value, object expected)
        {
            Assert.Equal(expected, NumericFieldValue.ConvertClamped(value, expected.GetType()));
        }

        [Fact]
        public void ConvertClamped_RoundsForIntegersOnly()
        {
            Assert.Equal(3, NumericFieldValue.ConvertClamped(2.6m, typeof(int)));
            Assert.Equal(2.6m, NumericFieldValue.ConvertClamped(2.6m, typeof(decimal)));
        }

        [Fact]
        public void ToDecimalClamped_TakesEveryFloat()
        {
            Assert.Equal(1.5m, NumericFieldValue.ToDecimalClamped(1.5f));
            Assert.Equal(0m, NumericFieldValue.ToDecimalClamped(float.NaN));
            Assert.Equal(decimal.MaxValue, NumericFieldValue.ToDecimalClamped(float.PositiveInfinity));
            Assert.Equal(decimal.MinValue, NumericFieldValue.ToDecimalClamped(float.MinValue));
        }

        [Fact]
        public void ToIntClamped_TakesEveryInteger()
        {
            Assert.Equal(-7, NumericFieldValue.ToIntClamped(-7m));
            Assert.Equal(int.MaxValue, NumericFieldValue.ToIntClamped(ulong.MaxValue));
            Assert.Equal(int.MinValue, NumericFieldValue.ToIntClamped(long.MinValue));
        }
    }
}
