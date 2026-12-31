"""Where a program of the 3DS spends its time, asked of Azahar's debugger many times over.

Usage: profile-3ds.py SAMPLES OUT [AFTER]
run-azahar.sh starts it when PROFILE=SAMPLES is in the environment. AFTER: a file and a
word in it to wait for, as FILE:WORD. Each line of OUT is the address the processor was
at and the one it returns to; report-3ds.py names them.
"""

import socket
import sys
import time


class Stub:
    def __init__(self) -> None:
        for _ in range(200):
            try:
                self.line = socket.create_connection(("127.0.0.1", 24689), timeout=20)
                break
            except OSError:
                time.sleep(0.2)
        self.kept = b""

    def send(self, body: bytes) -> None:
        self.line.sendall(b"$" + body + b"#%02x" % (sum(body) & 255))

    def read(self) -> bytes:
        while True:
            start = self.kept.find(b"$")
            end = self.kept.find(b"#", start + 1)
            if start >= 0 and end >= 0 and len(self.kept) >= end + 3:
                body = self.kept[start + 1:end]
                self.kept = self.kept[end + 3:]
                self.line.sendall(b"+")
                return body
            more = self.line.recv(65536)
            if not more:
                raise EOFError
            self.kept += more


def word(text: bytes, at: int) -> int:
    return int.from_bytes(bytes.fromhex(text[at * 8:at * 8 + 8].decode()), "little")


def main() -> None:
    samples, out = int(sys.argv[1]), sys.argv[2]
    stub = Stub()
    if len(sys.argv) > 3:
        path, _, wanted = sys.argv[3].rpartition(":")
        while True:
            try:
                if wanted in open(path, encoding="utf-8", errors="replace").read():
                    break
            except OSError:
                pass
            time.sleep(0.2)
    # Asked why it stopped, it stops, for the first time
    stub.send(b"?")
    stub.read()
    stub.send(b"vCont;c")
    with open(out, "w", encoding="utf-8") as file:
        for number in range(samples):
            time.sleep(0.03 + (number * 7 % 11) * 0.0021)
            stub.line.sendall(b"\x03")
            stub.read()
            stub.send(b"g")
            registers = stub.read()
            file.write(f"{word(registers, 15):x} {word(registers, 14):x}\n")
            stub.send(b"vCont;c")


main()
