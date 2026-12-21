#include "leakcheck.h"
#include "core.h"

#include <stdio.h>
#include <stdlib.h>

/* Reads the whole file in binary mode. Returns NULL on error.
 * A '\0' is added at the end of the buffer; *len is the length
 * without it. The caller must free() the result. */
static char *read_file(const char *path, size_t *len)
{
    FILE *f = fopen(path, "rb");
    char *buf = NULL, *tmp;
    size_t cap = 0, n = 0, got;

    if (f == NULL) return NULL;
    for (;;) {
        if (n == cap) {
            cap = cap ? cap * 2 : 4096;
            tmp = (char *)realloc(buf, cap + 1);
            if (tmp == NULL) { free(buf); fclose(f); return NULL; }
            buf = tmp;
        }
        got = fread(buf + n, 1, cap - n, f);
        n += got;
        if (got == 0) break;
    }
    if (ferror(f)) { free(buf); fclose(f); return NULL; }
    fclose(f);
    buf[n] = '\0';
    *len = n;
    return buf;
}

static int is_space_char(char c)
{
    return c == ' ' || c == '\t' || c == '\r' || c == '\v' || c == '\f';
}

/* Parses a base token as a decimal integer. Returns 1 on success.
 * Very large values are saturated, so they are reported as out of
 * range instead of overflowing int. */
static int parse_base(const char *s, int *out)
{
    size_t i = 0;
    int negative = 0;
    int value = 0;

    if (s[i] == '+' || s[i] == '-') {
        negative = s[i] == '-';
        i++;
    }
    if (s[i] == '\0') {
        return 0;
    }
    for (; s[i] != '\0'; i++) {
        if (s[i] < '0' || s[i] > '9') {
            return 0;
        }
        if (value < 1000) {
            value = value * 10 + (s[i] - '0');
        }
    }
    *out = negative ? -value : value;
    return 1;
}

/* Processes one input line and prints the result or an error.
 * Returns 1 if an error was printed, otherwise 0. */
static int process_line(char *line, size_t len)
{
    char *words[3];
    char result[BASE_BUF_SIZE];
    size_t i = 0;
    int count = 0;
    int from, to;
    base_status status;

    for (i = 0; i < len; i++) {
        if (line[i] == '\0') {
            printf("ERROR: bad line\n");
            return 1;
        }
    }

    i = 0;
    while (i < len) {
        while (i < len && is_space_char(line[i])) {
            line[i] = '\0';
            i++;
        }
        if (i >= len) {
            break;
        }
        if (count < 3) {
            words[count] = line + i;
        }
        count++;
        while (i < len && !is_space_char(line[i])) {
            i++;
        }
    }

    if (count == 0) {
        return 0;
    }
    if (count != 3 || !parse_base(words[1], &from) ||
        !parse_base(words[2], &to)) {
        printf("ERROR: bad line\n");
        return 1;
    }
    if (from < BASE_MIN || from > BASE_MAX ||
        to < BASE_MIN || to > BASE_MAX) {
        printf("ERROR: base out of range\n");
        return 1;
    }

    status = base_convert(words[0], from, to, result, sizeof(result));
    if (status == BASE_OK) {
        printf("%s\n", result);
        return 0;
    }
    if (status == BASE_ERR_DIGIT) {
        printf("ERROR: invalid digit\n");
    } else if (status == BASE_ERR_OVERFLOW) {
        printf("ERROR: overflow\n");
    } else if (status == BASE_ERR_RANGE) {
        printf("ERROR: base out of range\n");
    } else {
        printf("ERROR: bad line\n");
    }
    return 1;
}

int main(int argc, char **argv)
{
    char *data;
    size_t n = 0;
    size_t start = 0;
    int had_error = 0;

    LEAKCHECK_INIT();
    if (argc != 2) {
        printf("USAGE: base <file>\n");
        return 2;
    }
    data = read_file(argv[1], &n);
    if (data == NULL) {
        printf("ERROR: cannot read file\n");
        return 1;
    }

    while (start < n) {
        size_t end = start;
        while (end < n && data[end] != '\n') {
            end++;
        }
        if (end < n) {
            data[end] = '\0';
        }
        if (process_line(data + start, end - start)) {
            had_error = 1;
        }
        start = end + 1;
    }

    free(data);
    return had_error ? 1 : 0;
}
