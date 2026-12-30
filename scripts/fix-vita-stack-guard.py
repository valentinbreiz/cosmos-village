"""Makes the objects of NativeAOT-LLVM acceptable to vita-elf-create.

LLVM reads __stack_chk_guard through the GOT (R_ARM_GOT_PREL). vita-elf-create
rejects that relocation, and nothing relocates a GOT in a Vita module. Each one
becomes an R_ARM_REL32 to __stack_chk_guard_pointer, a variable that holds the
same address and that the caller links in. Both relocations compute S + A - P,
so the code does not change.

Usage: fix-vita-stack-guard.py OBJCOPY FILE.o...
"""

import struct
import subprocess
import sys

R_ARM_REL32 = 3
R_ARM_GOT_PREL = 96
SHT_REL = 9
SYMBOL = b"__stack_chk_guard"


def patch(path: str) -> int:
    with open(path, "rb") as file:
        data = bytearray(file.read())
    if data[:6] != b"\x7fELF\x01\x01":
        raise SystemExit(f"{path}: not a 32-bit little-endian ELF")
    table, = struct.unpack_from("<I", data, 0x20)
    size, count = struct.unpack_from("<HH", data, 0x2E)
    sections = [struct.unpack_from("<10I", data, table + i * size) for i in range(count)]
    changed = 0
    for section in sections:
        if section[1] != SHT_REL:
            continue
        symbols = sections[section[6]]
        strings = sections[symbols[6]]
        for offset in range(section[4], section[4] + section[5], 8):
            info, = struct.unpack_from("<I", data, offset + 4)
            name_offset, = struct.unpack_from("<I", data, symbols[4] + (info >> 8) * 16)
            start = strings[4] + name_offset
            name = bytes(data[start:data.index(0, start)])
            if info & 0xFF == R_ARM_GOT_PREL:
                if name != SYMBOL:
                    raise SystemExit(f"{path}: GOT access to {name.decode()} is not handled")
                struct.pack_into("<I", data, offset + 4, (info & ~0xFF) | R_ARM_REL32)
                changed += 1
            elif name == SYMBOL:
                raise SystemExit(f"{path}: direct access to {name.decode()} is not handled")
    with open(path, "wb") as file:
        file.write(data)
    return changed


def main() -> None:
    objcopy, *files = sys.argv[1:]
    for path in files:
        changed = patch(path)
        if changed:
            name = SYMBOL.decode()
            subprocess.run([objcopy, f"--redefine-sym={name}={name}_pointer", path], check=True)
        print(f"{path}: {changed} stack guard accesses")


if __name__ == "__main__":
    main()
