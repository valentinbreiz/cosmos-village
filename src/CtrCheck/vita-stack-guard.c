// See scripts/fix-vita-stack-guard.py.
#include <stdint.h>

extern uintptr_t __stack_chk_guard;
uintptr_t *const __stack_chk_guard_pointer = &__stack_chk_guard;
