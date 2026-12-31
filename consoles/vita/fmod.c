// The % of C# on numbers with a point. That of the Vita's C library takes one bit of the quotient after the other, some four hundred
// instructions for a time in milliseconds; the game asks for hundreds a picture. This one divides, and gives the same to the last bit.
#include <math.h>
#include <stdint.h>

double __real_fmod(double x, double y);

// Without it a compiler could keep more bits than a double has, or put two operations in one: what follows counts on neither
#pragma STDC FP_CONTRACT OFF

double __wrap_fmod(double x, double y)
{
    const double ax = fabs(x), ay = fabs(y);
    if (ax < ay) {
        return x;
    }

    const double quotient = ax / ay;
    // Written so that what is no number goes the long way. The products below need room above and below them
    if (!(quotient < 2147483648.0 && ax < 1e150 && ay > 1e-150)) {
        return __real_fmod(x, y);
    }

    const double n = (double)(int32_t)quotient;
    // n * ay as the sum of two numbers (Dekker), exactly: n has 31 bits, so ay in halves of 27 and 26 is enough
    const double product = n * ay;
    const double big = 134217729.0 * ay, high = big - (big - ay), low = ay - high;
    const double much = 134217729.0 * n, top = much - (much - n), rest = n - top;
    const double error = ((top * high - product) + top * low + rest * high) + rest * low;
    double left = (ax - product) - error;
    // The division was rounded: one too many, at most
    if (left < 0) {
        left += ay;
    } else if (left >= ay) {
        left -= ay;
    }

    return copysign(left, x);
}
