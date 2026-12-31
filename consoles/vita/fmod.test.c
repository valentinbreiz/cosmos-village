// Against the fmod of this machine: gcc -O2 -ffp-contract=off -o /tmp/t fmod.test.c -lm && /tmp/t
#include <math.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
double __real_fmod(double x, double y) { return fmod(x, y); }
#include "fmod.c"
static uint64_t s = 88172645463325252ull;
static uint64_t next(void) { s ^= s << 13; s ^= s >> 7; s ^= s << 17; return s; }
static double any(int spread) { uint64_t m = next() & 0xfffffffffffffull; int e = 1023 + (int)(next() % (2 * spread)) - spread; uint64_t b = (next() & 1) << 63 | (uint64_t)e << 52 | m; double d; memcpy(&d, &b, 8); return d; }
int main(void) {
    long wrong = 0, taken = 0, all = 0;
    double special[] = {0, -0.0, 1, -1, 0.5, INFINITY, -INFINITY, NAN, 5e-324, 2.2250738585072014e-308, 1.7976931348623157e308, 1e150, 1e-150, 4294967296.0, 2147483648.0, 2147483647.0, 9007199254740992.0};
    #define TRY(X, Y) do { double a_ = (X), b_ = (Y), r = __wrap_fmod(a_, b_), t = fmod(a_, b_); all++; if (memcmp(&r, &t, 8) && !(isnan(r) && isnan(t))) { if (wrong++ < 5) printf("%a %% %a: %a, not %a\n", a_, b_, r, t); } } while (0)
    for (int i = 0; i < 17; i++) for (int j = 0; j < 17; j++) TRY(special[i], special[j]);
    for (long i = 0; i < 60000000; i++) { TRY(any(20), any(20)); }
    for (long i = 0; i < 20000000; i++) { TRY(any(600), any(600)); }
    for (long i = 0; i < 60000000; i++) { double y = (double)(next() % 100000 + 1) / (1 << (next() % 4)); TRY((double)(next() % 1798652760000ull) + (next() % 3 ? 0 : (double)(next() % 1000000) / 1e6), y); }
    // around a multiple, where the quotient rounds the wrong way
    for (long i = 0; i < 60000000; i++) { double y = any(12), x = (double)(int32_t)(next() & 0x7fffffff) * y; int k = (int)(next() % 5) - 2; while (k > 0) { x = nextafter(x, INFINITY); k--; } while (k < 0) { x = nextafter(x, -INFINITY); k++; } TRY(x, y); }
    printf("%ld tried, %ld wrong\n", all, wrong);
    return wrong != 0;
}
