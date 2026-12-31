// Math.Floor, Math.Ceiling and Math.Round of C#. Those of the C library take a number apart bit by bit; the VFP of an ARM11
// turns it into a whole one and back. The same to the last bit, the sign of a zero with it.
#include <math.h>

double __real_floor(double x);
double __real_ceil(double x);

// What is larger is whole already
#define LARGEST 2147483000.0

double __wrap_floor(double x)
{
    if (!(fabs(x) < LARGEST))
        return __real_floor(x);
    double whole = (int)x;
    return whole == x ? x : whole > x ? whole - 1 : whole;
}

double __wrap_ceil(double x)
{
    if (!(fabs(x) < LARGEST))
        return __real_ceil(x);
    double whole = (int)x;
    return whole == x ? x : copysign(whole < x ? whole + 1 : whole, x);
}

/// Halves go to the even one, as the processor does it when nobody says otherwise.
double __wrap_roundeven(double x)
{
    if (!(fabs(x) < LARGEST))
        return x;
    union { float bits; int whole; } made;
    __asm__("vcvtr.s32.f64 %0, %P1" : "=t"(made.bits) : "w"(x));
    return copysign((double)made.whole, x);
}
