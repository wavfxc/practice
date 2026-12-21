using System;
using System.IO;
using PartA.Cli;
using PartA.Core;
using Xunit;

namespace PartA.Tests
{
    public class BaseConverterTests
    {
        [Fact]
        public void Convert_DecimalToHex_ReturnsFF()
        {
            // Arrange
            string number = "255";

            // Act
            string result = BaseConverter.Convert(number, 10, 16);

            // Assert
            Assert.Equal("FF", result);
        }

        [Fact]
        public void Convert_NegativeBinaryToDecimal_ReturnsNegativeTen()
        {
            // Arrange
            string number = "-1010";

            // Act
            string result = BaseConverter.Convert(number, 2, 10);

            // Assert
            Assert.Equal("-10", result);
        }

        [Theory]
        [InlineData("255", 10, 2, "11111111")]
        [InlineData("35", 10, 36, "Z")]
        [InlineData("Z", 36, 10, "35")]
        [InlineData("-0", 10, 16, "0")]
        public void Convert_ValidNumbers_ReturnsExpectedResult(
            string number, int fromBase, int toBase, string expected)
        {
            // Arrange
            string input = number;

            // Act
            string result = BaseConverter.Convert(input, fromBase, toBase);

            // Assert
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_LowercaseDigits_ReturnsUppercaseResult()
        {
            // Arrange
            string number = "ff";

            // Act
            string result = BaseConverter.Convert(number, 16, 16);

            // Assert
            Assert.Equal("FF", result);
        }

        [Fact]
        public void Parse_Zero_ReturnsZero()
        {
            // Arrange
            string number = "0";

            // Act
            long result = BaseConverter.Parse(number, 10);

            // Assert
            Assert.Equal(0L, result);
        }

        [Fact]
        public void Format_Zero_ReturnsZero()
        {
            // Arrange
            long value = 0L;

            // Act
            string result = BaseConverter.Format(value, 2);

            // Assert
            Assert.Equal("0", result);
        }

        [Fact]
        public void Parse_MinusZero_ReturnsZero()
        {
            // Arrange
            string number = "-0";

            // Act
            long result = BaseConverter.Parse(number, 10);

            // Assert
            Assert.Equal(0L, result);
        }

        [Fact]
        public void Parse_LeadingZeros_ReturnsValue()
        {
            // Arrange
            string number = "000255";

            // Act
            long result = BaseConverter.Parse(number, 10);

            // Assert
            Assert.Equal(255L, result);
        }

        [Fact]
        public void Parse_LongMaxValue_ReturnsLongMaxValue()
        {
            // Arrange
            string number = "9223372036854775807";

            // Act
            long result = BaseConverter.Parse(number, 10);

            // Assert
            Assert.Equal(long.MaxValue, result);
        }

        [Fact]
        public void Format_LongMaxValue_ReturnsExpectedHex()
        {
            // Arrange
            long value = long.MaxValue;

            // Act
            string result = BaseConverter.Format(value, 16);

            // Assert
            Assert.Equal("7FFFFFFFFFFFFFFF", result);
        }

        [Fact]
        public void Parse_LongMinValue_ReturnsLongMinValue()
        {
            // Arrange
            string number = "-9223372036854775808";

            // Act
            long result = BaseConverter.Parse(number, 10);

            // Assert
            Assert.Equal(long.MinValue, result);
        }

        [Fact]
        public void Format_LongMinValue_ReturnsExpectedBinary()
        {
            // Arrange
            long value = long.MinValue;
            string expected = "-1" + new string('0', 63);

            // Act
            string result = BaseConverter.Format(value, 2);

            // Assert
            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData("9223372036854775808")]
        [InlineData("-9223372036854775809")]
        [InlineData("999999999999999999999999999999")]
        public void Parse_Overflow_ThrowsBaseException(string number)
        {
            // Arrange
            string input = number;

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Parse(input, 10));

            // Assert
            Assert.Equal("overflow", exception.Message);
        }

        [Theory]
        [InlineData("19", 8)]
        [InlineData("8", 8)]
        [InlineData("2", 2)]
        [InlineData("G", 16)]
        public void Parse_DigitEqualToBase_ThrowsBaseException(
            string number, int numberBase)
        {
            // Arrange
            string input = number;

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Parse(input, numberBase));

            // Assert
            Assert.Equal("invalid digit", exception.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("-")]
        [InlineData("+10")]
        [InlineData("10.5")]
        [InlineData("1_000")]
        public void Parse_InvalidCharacters_ThrowsBaseException(string number)
        {
            // Arrange
            string input = number;

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Parse(input, 10));

            // Assert
            Assert.Equal("invalid digit", exception.Message);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(37)]
        public void Parse_BaseOutOfRange_ThrowsBaseException(int numberBase)
        {
            // Arrange
            string number = "10";

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Parse(number, numberBase));

            // Assert
            Assert.Equal("base out of range", exception.Message);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(37)]
        public void Format_BaseOutOfRange_ThrowsBaseException(int numberBase)
        {
            // Arrange
            long value = 10L;

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Format(value, numberBase));

            // Assert
            Assert.Equal("base out of range", exception.Message);
        }

        [Fact]
        public void Convert_ToBaseOutOfRange_ThrowsBaseException()
        {
            // Arrange
            string number = "255";

            // Act
            BaseException exception = Assert.Throws<BaseException>(
                () => BaseConverter.Convert(number, 10, 37));

            // Assert
            Assert.Equal("base out of range", exception.Message);
        }

        [Fact]
        public void Parse_Null_ThrowsArgumentNullException()
        {
            // Arrange
            string number = null;

            // Act
            ArgumentNullException exception =
                Assert.Throws<ArgumentNullException>(
                    () => BaseConverter.Parse(number, 10));

            // Assert
            Assert.Equal("s", exception.ParamName);
        }

        [Fact]
        public void FormatThenParse_RandomValues_ReturnsOriginalValue()
        {
            // Arrange
            var random = new Random(42);
            byte[] bytes = new byte[8];

            for (int i = 0; i < 200; i++)
            {
                random.NextBytes(bytes);
                long expected = BitConverter.ToInt64(bytes, 0);
                int numberBase = random.Next(
                    BaseConverter.MinBase, BaseConverter.MaxBase + 1);

                // Act
                string formatted = BaseConverter.Format(expected, numberBase);
                long actual = BaseConverter.Parse(formatted, numberBase);

                // Assert
                Assert.Equal(expected, actual);
            }
        }

        [Fact]
        public void Run_ExampleFile_ReturnsExpectedOutputAndCode()
        {
            // Arrange
            string examplesPath = Path.Combine(
                AppContext.BaseDirectory, "examples");
            string[] inputFiles = Directory.GetFiles(examplesPath, "*.in");
            Array.Sort(inputFiles);
            Assert.NotEmpty(inputFiles);

            foreach (string inputFile in inputFiles)
            {
                string expectedFile = Path.ChangeExtension(inputFile, ".out");
                string expected = File.ReadAllText(expectedFile)
                    .Replace("\r\n", "\n");
                int expectedCode = expected.StartsWith(
                    "ERROR: ", StringComparison.Ordinal) ? 1 : 0;
                var output = new StringWriter { NewLine = "\n" };

                // Act
                int actualCode = Program.Run(new[] { inputFile }, output);
                string actual = output.ToString().Replace("\r\n", "\n");

                // Assert
                Assert.Equal(expected, actual);
                Assert.Equal(expectedCode, actualCode);
            }
        }
    }
}
