/* Вариант 6. Перевод целых чисел между системами счисления 2..36.
 * Диапазон: long long (-9223372036854775808 .. 9223372036854775807).
 * Цифры: 0-9, A-Z (регистр при вводе не важен), вывод - заглавными. */
#ifndef BASE_CORE_H
#define BASE_CORE_H

#include <stddef.h>

#define BASE_MIN 2
#define BASE_MAX 36
#define BASE_BUF_SIZE 66   /* '-' + 64 двоичные цифры + '\0' */

typedef enum {
    BASE_OK = 0,
    BASE_ERR_ARG,
    BASE_ERR_RANGE,     /* основание вне 2..36 */
    BASE_ERR_DIGIT,     /* пустое число или недопустимая цифра */
    BASE_ERR_OVERFLOW,
    BASE_ERR_BUFFER
} base_status;

base_status base_parse(const char *s, int base, long long *out);
base_status base_format(long long v, int base, char *out, size_t cap);
base_status base_convert(const char *s, int from, int to, char *out, size_t cap);

const char *base_status_text(base_status s);

#endif
