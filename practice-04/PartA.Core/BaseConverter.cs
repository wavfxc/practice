using System;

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
            ReadOnlySpan<char> digits = negative ? text[1..] : text;
            if (digits.IsEmpty)
            {
                throw new BaseException("invalid digit");
            }

            // Модуль long.MinValue на единицу больше long.MaxValue.
            ulong limit = negative
                ? (ulong)long.MaxValue + 1UL
                : (ulong)long.MaxValue;
            ulong value = 0UL;
            bool overflow = false;

            // Один проход по цифрам. Переполнение запоминается флагом и
            // выбрасывается после цикла: недопустимая цифра важнее
            // возможного переполнения, как в C-версии.
            foreach (char c in digits)
            {
                int digitValue = DigitValue(c);
                if (digitValue < 0 || digitValue >= numberBase)
                {
                    throw new BaseException("invalid digit");
                }

                ulong digit = (ulong)digitValue;
                overflow |= value > (limit - digit) / (ulong)numberBase;
                value = overflow ? value : value * (ulong)numberBase + digit;
            }

            if (overflow)
            {
                throw new BaseException("overflow");
            }
            if (!negative)
            {
                return (long)value;
            }
            return value == limit ? long.MinValue : -(long)value;
        }

        public static string Format(long value, int numberBase)
        {
            CheckBase(numberBase);

            // long.MinValue по основанию 2: знак и 64 цифры.
            Span<char> buffer = stackalloc char[65];
            int position = buffer.Length;
            ulong magnitude = value < 0
                ? unchecked(0UL - (ulong)value)
                : (ulong)value;
            ulong divisor = (ulong)numberBase;

            // Цифры получаются от младшей к старшей и записываются с конца.
            do
            {
                ulong digit = magnitude % divisor;
                buffer[--position] = (char)(digit < 10UL
                    ? '0' + (int)digit
                    : 'A' + (int)digit - 10);
                magnitude /= divisor;
            } while (magnitude > 0UL);

            if (value < 0)
            {
                buffer[--position] = '-';
            }
            return new string(buffer[position..]);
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
