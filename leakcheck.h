/*
 * leakcheck.h - поиск утечек памяти в Debug-сборке MSVC.
 *
 * Подключать ПЕРВОЙ строкой в каждом .c файле:  #include "leakcheck.h"
 * В начале main() один раз вызвать:            LEAKCHECK_INIT();
 *
 * При выходе из программы CRT сам напечатает в stderr список
 * невыведенных блоков ("Detected memory leaks!") с файлом и строкой malloc.
 * В Release-сборке и в gcc/MinGW макрос ничего не делает.
 */
#ifndef LEAKCHECK_H
#define LEAKCHECK_H

#ifdef _MSC_VER
#  ifndef _CRT_SECURE_NO_WARNINGS
#    define _CRT_SECURE_NO_WARNINGS   /* fopen, strcpy и т.п. без C4996 */
#  endif
#  ifdef _DEBUG
#    define _CRTDBG_MAP_ALLOC
#    include <stdlib.h>
#    include <crtdbg.h>
     /* отчёт в stderr (по умолчанию он уходит только в окно Output отладчика) */
#    define LEAKCHECK_INIT() do {                                           \
         _CrtSetDbgFlag(_CRTDBG_ALLOC_MEM_DF | _CRTDBG_LEAK_CHECK_DF);      \
         _CrtSetReportMode(_CRT_WARN, _CRTDBG_MODE_FILE);                   \
         _CrtSetReportFile(_CRT_WARN, _CRTDBG_FILE_STDERR);                 \
     } while (0)
#  endif
#endif

#ifndef LEAKCHECK_INIT
#  define LEAKCHECK_INIT() ((void)0)
#endif

#endif /* LEAKCHECK_H */
