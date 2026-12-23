using System;
using System.Text;

namespace PartA.Core
{
    /// <summary>Ошибка перевода. Message - текст ошибки из ТЗ.</summary>
    public class BaseException(string message) : Exception(message) { }

    /// <summary>Перевод целых (long) между системами счисления 2..36.</summary>
    public static class BaseConverter
    {
        public const int MinBase = 2;
        public const int MaxBase = 36;

        public static long Parse(string s, int numberBase)
        {
            ArgumentNullException.ThrowIfNull(s);
            CheckBase(numberBase);

            ReadOnlySpan<char> text = s.AsSpan();
            bool negative = text is ['-', ..];
            if (negative)
            {
                text = text[1..];
            }
            if (text.IsEmpty)
            {
                throw new BaseException("invalid digit");
            }

            // Сначала проверяем все цифры, как в C-версии: недопустимая
            // цифра важнее возможного переполнения.
            foreach (char c in text)
            {
                int digit = DigitValue(c);
                if (digit < 0 || digit >= numberBase)
                {
                    throw new BaseException("invalid digit");
                }
            }

            // Модуль long.MinValue на единицу больше long.MaxValue.
            ulong limit = negative
                ? (ulong)long.MaxValue + 1UL
                : (ulong)long.MaxValue;
            ulong value = 0UL;

            foreach (char c in text)
            {
                ulong digit = (ulong)DigitValue(c);
                if (value > (limit - digit) / (ulong)numberBase)
                {
                    throw new BaseException("overflow");
                }
                value = value * (ulong)numberBase + digit;
            }

            return (negative, value == limit) switch
            {
                (false, _) => (long)value,
                (true, true) => long.MinValue,
                _ => -(long)value
            };
        }

        public static string Format(long value, int numberBase)
        {
            CheckBase(numberBase);

            ulong magnitude = value < 0
                ? unchecked(0UL - (ulong)value)
                : (ulong)value;
            char[] digits = new char[64];
            int count = 0;

            // Цифры получаются от младшей к старшей.
            do
            {
                ulong digit = magnitude % (ulong)numberBase;
                if (digit < 10UL)
                {
                    digits[count] = (char)('0' + (int)digit);
                }
                else
                {
                    digits[count] = (char)('A' + (int)digit - 10);
                }
                count++;
                magnitude /= (ulong)numberBase;
            } while (magnitude > 0UL);

            StringBuilder result = new StringBuilder();
            if (value < 0)
            {
                result.Append('-');
            }
            for (int i = count - 1; i >= 0; i--)
            {
                result.Append(digits[i]);
            }
            return result.ToString();
        }

        /// <summary>Основание toBase проверяется первым.</summary>
        public static string Convert(string s, int fromBase, int toBase)
        {
            CheckBase(toBase);
            long value = Parse(s, fromBase);
            return Format(value, toBase);
        }

        private static void CheckBase(int numberBase)
        {
            if (numberBase is < MinBase or > MaxBase)
            {
                throw new BaseException("base out of range");
            }
        }

        private static int DigitValue(char c) => c switch
        {
            >= '0' and <= '9' => c - '0',
            >= 'A' and <= 'Z' => c - 'A' + 10,
            >= 'a' and <= 'z' => c - 'a' + 10,
            _ => -1
        };
    }
}
