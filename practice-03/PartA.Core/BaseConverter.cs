using System;
using System.Text;

namespace PartA.Core
{
    /// <summary>Ошибка перевода. Message - текст ошибки из ТЗ.</summary>
    public class BaseException : Exception
    {
        public BaseException(string message) : base(message) { }
    }

    /// <summary>Перевод целых (long) между системами счисления 2..36.</summary>
    public static class BaseConverter
    {
        public const int MinBase = 2;
        public const int MaxBase = 36;

        public static long Parse(string s, int numberBase)
        {
            if (s == null)
            {
                throw new ArgumentNullException("s");
            }
            CheckBase(numberBase);

            int index = 0;
            bool negative = false;
            if (index < s.Length && s[index] == '-')
            {
                negative = true;
                index++;
            }
            if (index >= s.Length)
            {
                throw new BaseException("invalid digit");
            }

            // Сначала проверяем все цифры, как в C-версии: недопустимая
            // цифра важнее возможного переполнения.
            for (int i = index; i < s.Length; i++)
            {
                int digit = DigitValue(s[i]);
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

            for (int i = index; i < s.Length; i++)
            {
                ulong digit = (ulong)DigitValue(s[i]);
                if (value > (limit - digit) / (ulong)numberBase)
                {
                    throw new BaseException("overflow");
                }
                value = value * (ulong)numberBase + digit;
            }

            if (!negative)
            {
                return (long)value;
            }
            if (value == limit)
            {
                return long.MinValue;
            }
            return -(long)value;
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
            if (numberBase < MinBase || numberBase > MaxBase)
            {
                throw new BaseException("base out of range");
            }
        }

        private static int DigitValue(char c)
        {
            if (c >= '0' && c <= '9')
            {
                return c - '0';
            }
            if (c >= 'A' && c <= 'Z')
            {
                return c - 'A' + 10;
            }
            if (c >= 'a' && c <= 'z')
            {
                return c - 'a' + 10;
            }
            return -1;
        }
    }
}
