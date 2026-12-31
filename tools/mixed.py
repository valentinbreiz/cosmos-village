#!/usr/bin/env python3
"""mixed.py PIPE FILE [MANY]: what several streams of one emulator write in that pipe, put together in FILE. SDL's "disk" sound has one
name for all of them: in a plain file each would write over the others. They go at the same pace, by blocks of 4096 bytes."""
import array
import os
import sys

pipe, name, many = sys.argv[1], sys.argv[2], int(sys.argv[3]) if len(sys.argv) > 3 else 2
os.mkfifo(pipe)
print("ready", flush=True)
with open(pipe, "rb", buffering=0) as come, open(name, "wb") as file:
    blocks = []
    while block := come.read(4096):
        while len(block) < 4096 and (more := come.read(4096 - len(block))):
            block += more
        blocks.append(array.array("h", block[:len(block) & ~1]))
        if len(blocks) == many:
            file.write(array.array("h", (max(-32768, min(32767, sum(one))) for one in zip(*blocks))).tobytes())
            file.flush()
            blocks = []
