using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using PartA.Core;

namespace PartA.Cli
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            // Latin1: каждый байт файла -> один char и обратно.
            var output = new StreamWriter(Console.OpenStandardOutput(), Encoding.Latin1);
            output.NewLine = "\r\n";
            try
            {
                return Run(args, output);
            }
            finally
            {
                output.Flush();
            }
        }

        internal static int Run(string[] args, TextWriter output)
        {
            string path;
            bool native = false;

            if (args.Length == 1 && args[0] != "--native")
            {
                path = args[0];
            }
            else if (args.Length == 2 && args[1] == "--native")
            {
                path = args[0];
                native = true;
            }
            else
            {
                output.WriteLine("USAGE: base <file>");
                return 2;
            }

            byte[] data = ReadFile(path);
            if (data == null)
            {
                output.WriteLine("ERROR: cannot read file");
                return 1;
            }

            string text = Encoding.Latin1.GetString(data);
            bool hadError = false;

            try
            {
                foreach (string line in SplitLines(text))
                {
                    if (ProcessLine(line, native, output))
                    {
                        hadError = true;
                    }
                }
            }
            catch (DllNotFoundException)
            {
                output.WriteLine("ERROR: cannot load core.dll");
                return 1;
            }
            catch (BadImageFormatException)
            {
                output.WriteLine("ERROR: cannot load core.dll");
                return 1;
            }
            catch (EntryPointNotFoundException)
            {
                output.WriteLine("ERROR: cannot load core.dll");
                return 1;
            }

            return hadError ? 1 : 0;
        }

        /// <summary>Обрабатывает одну строку. Возвращает true, если была ошибка.</summary>
        private static bool ProcessLine(string line, bool native, TextWriter output)
        {
            if (line.IndexOf('\0') >= 0)
            {
                output.WriteLine("ERROR: bad line");
                return true;
            }

            List<string> words = SplitWords(line);
            if (words.Count == 0)
            {
                return false;
            }

            int fromBase;
            int toBase;
            if (words.Count != 3 ||
                !ParseBase(words[1], out fromBase) ||
                !ParseBase(words[2], out toBase))
            {
                output.WriteLine("ERROR: bad line");
                return true;
            }

            if (fromBase < BaseConverter.MinBase || fromBase > BaseConverter.MaxBase ||
                toBase < BaseConverter.MinBase || toBase > BaseConverter.MaxBase)
            {
                output.WriteLine("ERROR: base out of range");
                return true;
            }

            try
            {
                string result = native
                    ? NativeConvert(words[0], fromBase, toBase)
                    : BaseConverter.Convert(words[0], fromBase, toBase);
                output.WriteLine(result);
                return false;
            }
            catch (BaseException ex)
            {
                output.WriteLine("ERROR: " + ex.Message);
                return true;
            }
        }

        /// <summary>
        /// Разбирает основание как десятичное целое число. Разбор выполняется
        /// вручную и не зависит от культуры; очень большие значения насыщаются,
        /// чтобы затем сообщить base out of range, как C-версия.
        /// </summary>
        private static bool ParseBase(string s, out int value)
        {
            value = 0;
            int index = 0;
            bool negative = false;

            if (index < s.Length && (s[index] == '+' || s[index] == '-'))
            {
                negative = s[index] == '-';
                index++;
            }
            if (index >= s.Length)
            {
                return false;
            }

            int result = 0;
            for (; index < s.Length; index++)
            {
                char c = s[index];
                if (c < '0' || c > '9')
                {
                    return false;
                }
                if (result < 1000)
                {
                    result = result * 10 + (c - '0');
                }
            }

            value = negative ? -result : result;
            return true;
        }

        private static List<string> SplitWords(string line)
        {
            var words = new List<string>();
            int index = 0;

            while (index < line.Length)
            {
                while (index < line.Length && IsSpace(line[index]))
                {
                    index++;
                }
                if (index >= line.Length)
                {
                    break;
                }

                int start = index;
                while (index < line.Length && !IsSpace(line[index]))
                {
                    index++;
                }
                words.Add(line.Substring(start, index - start));
            }

            return words;
        }

        private static bool IsSpace(char c)
        {
            return c == ' ' || c == '\t' || c == '\r' || c == '\v' || c == '\f';
        }

        /// <summary>Вызывает base_convert из нативной библиотеки core.dll.</summary>
        private static string NativeConvert(string s, int fromBase, int toBase)
        {
            byte[] text = Encoding.Latin1.GetBytes(s);
            byte[] input = new byte[text.Length + 1];
            Array.Copy(text, input, text.Length);
            input[text.Length] = 0;

            byte[] buffer = new byte[66];
            int status = base_convert(
                input, fromBase, toBase, buffer, (UIntPtr)buffer.Length);
            if (status != 0)
            {
                IntPtr messagePtr = base_status_text(status);
                string message = Marshal.PtrToStringAnsi(messagePtr);
                throw new BaseException(message ?? "invalid digit");
            }

            int length = Array.IndexOf(buffer, (byte)0);
            if (length < 0)
            {
                length = buffer.Length;
            }
            return Encoding.Latin1.GetString(buffer, 0, length);
        }

        [DllImport("core", CallingConvention = CallingConvention.Cdecl)]
        private static extern int base_convert(
            byte[] s, int fromBase, int toBase, byte[] output, UIntPtr capacity);

        [DllImport("core", CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr base_status_text(int status);

        /// <summary>Содержимое файла или null, если файл не читается.</summary>
        private static byte[] ReadFile(string path)
        {
            try
            {
                return File.ReadAllBytes(path);
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
        }

        /// <summary>Строки текста: делим по '\n', '\r' в конце строки отбрасываем.</summary>
        private static List<string> SplitLines(string text)
        {
            var lines = new List<string>();
            int pos = 0;
            while (pos < text.Length)
            {
                int end = text.IndexOf('\n', pos);
                int next = end < 0 ? text.Length : end + 1;
                if (end < 0) end = text.Length;
                if (end > pos && text[end - 1] == '\r') end--;
                lines.Add(text.Substring(pos, end - pos));
                pos = next;
            }
            return lines;
        }
    }
}
