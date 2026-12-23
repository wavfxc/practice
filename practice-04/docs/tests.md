# Тест-дизайн

Ожидаемые результаты взяты из технического задания модуля перевода между системами счисления 2–36, а не из фактического вывода программы.

## Классы эквивалентности и границы

| ID | Класс или граница | Вход | Ожидаемый результат | Тест |
| --- | --- | --- | --- | --- |
| T1 | Обычный перевод | `Convert("255", 10, 16)` | `"FF"` | `Convert_DecimalToHex_ReturnsFF` |
| T2 | Обычный перевод отрицательного числа | `Convert("-1010", 2, 10)` | `"-10"` | `Convert_NegativeBinaryToDecimal_ReturnsNegativeTen` |
| T3 | Обычный перевод, основания 2 и 36 | `Convert("255", 10, 2)`, `Convert("35", 10, 36)`, `Convert("Z", 36, 10)` | `"11111111"`, `"Z"`, `"35"` | `Convert_ValidNumbers_ReturnsExpectedResult` |
| T4 | Регистр цифр | `Convert("ff", 16, 16)` | `"FF"` | `Convert_LowercaseDigits_ReturnsUppercaseResult` |
| T5 | Граница: ноль | `Parse("0", 10)`, `Format(0, 2)` | `0`, `"0"` | `Parse_Zero_ReturnsZero`, `Format_Zero_ReturnsZero` |
| T6 | Граница: минус ноль | `Parse("-0", 10)`, `Convert("-0", 10, 16)` | `0`, `"0"` | `Parse_MinusZero_ReturnsZero` |
| T7 | Ведущие нули | `Parse("000255", 10)` | `255` | `Parse_LeadingZeros_ReturnsValue` |
| T8 | Граница: `long.MaxValue` | `Parse("9223372036854775807", 10)`, `Format(long.MaxValue, 16)` | `long.MaxValue`, `"7FFFFFFFFFFFFFFF"` | `Parse_LongMaxValue_ReturnsLongMaxValue`, `Format_LongMaxValue_ReturnsExpectedHex` |
| T9 | Граница: `long.MinValue` | `Parse("-9223372036854775808", 10)`, `Format(long.MinValue, 2)` | `long.MinValue`, `"-" + "1" + 63 нуля` | `Parse_LongMinValue_ReturnsLongMinValue`, `Format_LongMinValue_ReturnsExpectedBinary` |
| T10 | Переполнение сверху | `Parse("9223372036854775808", 10)` | `BaseException`, `Message = "overflow"` | `Parse_Overflow_ThrowsBaseException` |
| T11 | Переполнение снизу | `Parse("-9223372036854775809", 10)` | `BaseException`, `Message = "overflow"` | `Parse_Overflow_ThrowsBaseException` |
| T12 | Очень длинное число | `Parse("999999999999999999999999999999", 10)` | `BaseException`, `Message = "overflow"` | `Parse_Overflow_ThrowsBaseException` |
| T13 | Цифра, равная основанию | `Parse("19", 8)` | `BaseException`, `Message = "invalid digit"` | `Parse_DigitEqualToBase_ThrowsBaseException` |
| T14 | Пустые и чужие символы | `Parse("", 10)`, `Parse("-", 10)`, `Parse("+10", 10)`, `Parse("10.5", 10)`, `Parse("1_000", 10)` | `BaseException`, `Message = "invalid digit"` | `Parse_InvalidCharacters_ThrowsBaseException` |
| T15 | Основание вне 2..36 | `Parse("10", 1)`, `Parse("10", 37)`, `Format(10, 1)`, `Format(10, 37)` | `BaseException`, `Message = "base out of range"` | `Parse_BaseOutOfRange_ThrowsBaseException`, `Format_BaseOutOfRange_ThrowsBaseException` |
| T16 | Проверка целевого основания в `Convert` | `Convert("255", 10, 37)` | `BaseException`, `Message = "base out of range"` | `Convert_ToBaseOutOfRange_ThrowsBaseException` |
| T17 | Недопустимый аргумент `null` | `Parse(null, 10)` | `ArgumentNullException` | `Parse_Null_ThrowsArgumentNullException` |
| T18 | Свойство: туда и обратно | Случайные значения `long` и основания 2..36, `new Random(42)`; сначала `Format`, затем `Parse` | Исходное значение | `FormatThenParse_RandomValues_ReturnsOriginalValue` |
| T19 | Консоль: пример из `examples` | `Program.Run` для `examples/01.in` | Вывод совпадает с `examples/01.out`, код возврата `0` | `Run_ExampleFile_ReturnsExpectedOutputAndCode` |

## Организация тестов

- Каждый тест устроен по схеме Arrange / Act / Assert и проверяет одно поведение.
- Имена тестов имеют вид `Метод_Условие_Результат`.
- Параметризованные проверки оформлены через `[Theory]` и `[InlineData]`.
- В тестах на исключения проверяются тип исключения и текст свойства `Message`.
- Случайные данные в тесте свойства создаются только с фиксированным seed `42`, поэтому результат повторяем.
- Тесты не зависят от порядка запуска и не используют общее изменяемое состояние.
