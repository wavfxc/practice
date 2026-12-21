#include "leakcheck.h"
#include "core.h"

#include <limits.h>

/* Returns the value of a digit, or -1 if the character is not a digit. */
static int digit_value(char c)
{
    if (c >= '0' && c <= '9') {
        return c - '0';
    }
    if (c >= 'A' && c <= 'Z') {
        return c - 'A' + 10;
    }
    if (c >= 'a' && c <= 'z') {
        return c - 'a' + 10;
    }
    return -1;
}

static int base_is_valid(int base)
{
    return base >= BASE_MIN && base <= BASE_MAX;
}

base_status base_parse(const char *s, int base, long long *out)
{
    size_t i = 0;
    int negative = 0;
    unsigned long long limit;
    unsigned long long value = 0;

    if (s == NULL || out == NULL) {
        return BASE_ERR_ARG;
    }
    if (!base_is_valid(base)) {
        return BASE_ERR_RANGE;
    }

    if (s[i] == '-') {
        negative = 1;
        i++;
    }
    if (s[i] == '\0') {
        return BASE_ERR_DIGIT;
    }

    /* First check that every character is a digit of this base. */
    for (; s[i] != '\0'; i++) {
        int d = digit_value(s[i]);
        if (d < 0 || d >= base) {
            return BASE_ERR_DIGIT;
        }
    }

    /* The magnitude of LLONG_MIN is one greater than LLONG_MAX. */
    if (negative) {
        limit = (unsigned long long)LLONG_MAX + 1ULL;
    } else {
        limit = (unsigned long long)LLONG_MAX;
    }

    i = negative ? 1 : 0;
    for (; s[i] != '\0'; i++) {
        unsigned long long d = (unsigned long long)digit_value(s[i]);
        if (value > (limit - d) / (unsigned long long)base) {
            return BASE_ERR_OVERFLOW;
        }
        value = value * (unsigned long long)base + d;
    }

    if (!negative) {
        *out = (long long)value;
    } else if (value == limit) {
        *out = LLONG_MIN;
    } else {
        *out = -(long long)value;
    }
    return BASE_OK;
}

base_status base_format(long long v, int base, char *out, size_t cap)
{
    char digits[64];
    size_t count = 0;
    size_t length;
    size_t pos = 0;
    unsigned long long value;

    if (out == NULL) {
        return BASE_ERR_ARG;
    }
    if (!base_is_valid(base)) {
        return BASE_ERR_RANGE;
    }

    if (v < 0) {
        value = (unsigned long long)(-(v + 1)) + 1ULL;
    } else {
        value = (unsigned long long)v;
    }

    /* Digits are produced from the least significant to the most. */
    do {
        unsigned long long d = value % (unsigned long long)base;
        if (d < 10ULL) {
            digits[count] = (char)('0' + (int)d);
        } else {
            digits[count] = (char)('A' + (int)d - 10);
        }
        count++;
        value /= (unsigned long long)base;
    } while (value > 0ULL);

    length = count + (v < 0 ? 1 : 0);
    if (cap < length + 1) {
        if (cap > 0) {
            out[0] = '\0';
        }
        return BASE_ERR_BUFFER;
    }

    if (v < 0) {
        out[pos] = '-';
        pos++;
    }
    while (count > 0) {
        count--;
        out[pos] = digits[count];
        pos++;
    }
    out[pos] = '\0';
    return BASE_OK;
}

base_status base_convert(const char *s, int from, int to, char *out, size_t cap)
{
    long long value;
    base_status status;

    if (s == NULL || out == NULL) {
        return BASE_ERR_ARG;
    }
    if (!base_is_valid(from) || !base_is_valid(to)) {
        return BASE_ERR_RANGE;
    }

    status = base_parse(s, from, &value);
    if (status != BASE_OK) {
        return status;
    }
    return base_format(value, to, out, cap);
}

const char *base_status_text(base_status s)
{
    switch (s) {
    case BASE_OK:
        return "ok";
    case BASE_ERR_ARG:
        return "bad argument";
    case BASE_ERR_RANGE:
        return "base out of range";
    case BASE_ERR_DIGIT:
        return "invalid digit";
    case BASE_ERR_OVERFLOW:
        return "overflow";
    case BASE_ERR_BUFFER:
        return "buffer too small";
    default:
        return "unknown error";
    }
}
