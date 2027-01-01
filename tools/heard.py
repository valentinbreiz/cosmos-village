#!/usr/bin/env python3
"""heard.py sound.raw [RATE [CHANNELS]]: when there is a sound in what an emulator played (SOUND=1 of scripts/run-*.sh), 16 bits a
sample, 48000 a second and two channels unless told: from, to, how long, how loud. A silence of 0.35 s parts two of them.
heard.py --like WAV... sound.raw [RATE [CHANNELS]]: and where each of these wavs is in it, by the shape of its loudness: 1 is the same."""
import array
import math
import sys
import wave

STEP = 0.02


def levels(samples, rate):
    """How loud each moment is."""
    many = int(rate * STEP)
    return [math.sqrt(sum(one * one for one in samples[at:at + many]) / many) for at in range(0, len(samples) - many, many)]


def likeness(one, other):
    a, b = sum(one) / len(one), sum(other) / len(other)
    up = sum((x - a) * (y - b) for x, y in zip(one, other))
    down = math.sqrt(sum((x - a) ** 2 for x in one) * sum((y - b) ** 2 for y in other))
    return up / down if down else 0


words, wavs = sys.argv[1:], []
if words[0] == "--like":
    words = words[1:]
    while words[0].endswith(".wav"):
        wavs.append(words.pop(0))
rate, channels = int(words[1]) if len(words) > 1 else 48000, int(words[2]) if len(words) > 2 else 2
with open(words[0], "rb") as file:
    data = file.read()
samples = array.array("h", data[:len(data) - len(data) % (2 * channels)])[::channels]
heard = levels(samples, rate)
print(f"{len(samples) / rate:.1f} s in all, the loudest sample {max(map(abs, samples), default=0)}")
start = last = None
for at, level in enumerate([*heard, *[0] * 40]):
    if level > 60:
        start = at if start is None else start
        last = at
    elif start is not None and at - last > 0.35 / STEP:
        if last - start > 3:
            print(f"from {start * STEP:.2f} to {(last + 1) * STEP:.2f} s: {(last + 1 - start) * STEP:.2f} s, loudest {max(map(abs, samples[int(start * STEP * rate):int((last + 1) * STEP * rate)]))}")
        start = None
for name in wavs:
    with wave.open(name) as file:
        own = levels(array.array("h", file.readframes(file.getnframes()))[::file.getnchannels()], file.getframerate())
    best, at = max(((likeness(own, heard[at:at + len(own)]), at) for at in range(max(1, len(heard) - len(own)))), default=(0, 0))
    print(f"{name.rsplit('/', 1)[-1]}: {len(own) * STEP:.2f} s, at {at * STEP:.2f} s, {best:.3f} alike")
