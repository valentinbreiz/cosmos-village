#!/usr/bin/env python3
"""wire.test.py: wire.c on a PC against servers of its own, those one may trust and those one may not.

Usage, without a network: scripts/box.sh /usr/bin/python3 -I consoles/Wire/wire.test.py OPENSSL [SHOWN.pem]
OPENSSL: one of 3.4 or later, which can make a certificate that is over. SHOWN.pem: what a site shows of itself,
of `openssl s_client -showcerts`, to be known by roots.pem."""
import base64
import ctypes
import datetime
import hashlib
import os
import socket
import ssl
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

HERE = Path(__file__).resolve().parent
LIBRARY = HERE.parent.parent / "out/wire/linux/libwire.so"
OPENING, OPEN, ENDED, FAILED = range(4)
NO_NETWORK, NOT_TRUSTED, CLOCK, BROKEN = 1, 2, 3, 4
WORK = Path(tempfile.mkdtemp())
OPENSSL = sys.argv[1]
wrong = 0


def run(*words, **more):
    return subprocess.run(words, check=True, capture_output=True, **more)


def day(days):
    return (datetime.datetime.now(datetime.timezone.utc) + datetime.timedelta(days=days)).strftime("%Y%m%d%H%M%SZ")


def key(name, curve):
    run(OPENSSL, "ecparam", "-name", curve, "-genkey", "-noout", "-out", WORK / f"{name}.key")


def certificate(name, by, subject, extensions, since=-1.0, until=90.0, curve="secp384r1", digest="-sha384"):
    """As Let's Encrypt's: keys of P-384 above, one of P-256 for the server."""
    key(name, curve)
    (WORK / f"{name}.ext").write_text(extensions)
    run(OPENSSL, "req", "-new", "-key", WORK / f"{name}.key", "-subj", f"/CN={subject}", "-out", WORK / f"{name}.csr")
    signer = ["-signkey", WORK / f"{name}.key"] if by is None else ["-CA", WORK / f"{by}.pem", "-CAkey", WORK / f"{by}.key", "-CAcreateserial"]
    run(OPENSSL, "x509", "-req", "-in", WORK / f"{name}.csr", *signer, digest, "-not_before", day(since), "-not_after", day(until),
        "-extfile", WORK / f"{name}.ext", "-out", WORK / f"{name}.pem")


ABOVE = "basicConstraints=critical,CA:TRUE\nkeyUsage=critical,keyCertSign,cRLSign\n"


def leaf(name, host, by="middle", **more):
    certificate(name, by, host, f"subjectAltName=DNS:{host}\nkeyUsage=critical,digitalSignature\nextendedKeyUsage=serverAuth\n", curve="prime256v1", **more)
    middle = (WORK / f"{by}.pem").read_text() if by in ("middle", "strange") else ""
    (WORK / f"{name}.chain").write_text((WORK / f"{name}.pem").read_text() + middle)


class Server:
    """Answers whoever comes with `talk`, over TLS with that certificate."""

    def __init__(self, name, talk, versions=None):
        self.context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER) if name else None
        if name:
            self.context.load_cert_chain(WORK / f"{name}.chain", WORK / f"{name}.key")
            if versions:
                self.context.minimum_version, self.context.maximum_version = versions
        self.talk, self.resumed = talk, []
        self.listening = socket.create_server(("127.0.0.1", 0))
        self.port = self.listening.getsockname()[1]
        threading.Thread(target=self.serve, daemon=True).start()

    def serve(self):
        while True:
            one, _ = self.listening.accept()
            threading.Thread(target=self.meet, args=(one,), daemon=True).start()

    def meet(self, one):
        try:
            if self.context:
                one = self.context.wrap_socket(one, server_side=True)
                self.resumed.append(one.session_reused)
            self.talk(one)
        except OSError:
            pass


def echo(one):
    while more := one.recv(65536):
        one.sendall(more)
    one.close()


wire = ctypes.CDLL(str(LIBRARY))


def check(what, good, more=""):
    global wrong
    wrong += not good
    print(("OK    " if good else "WRONG ") + what + (f": {more}" if more or not good else ""))


def opened(host, port, secure=1, wait=8.0):
    at = wire.wire_open(host.encode(), port, secure)
    until = time.monotonic() + wait
    while wire.wire_state(at) == OPENING and time.monotonic() < until:
        time.sleep(0.002)
    return at


def said(at):
    return f"state {wire.wire_state(at)}, error {wire.wire_error(at)}, detail {wire.wire_detail(at)}"


def read(at, size, wait=8.0):
    got, room, until = bytearray(), ctypes.create_string_buffer(4096), time.monotonic() + wait
    while len(got) < size and time.monotonic() < until:
        many = wire.wire_read(at, room, 4096)
        got += room.raw[:many]
        if not many:
            if wire.wire_state(at) >= ENDED and not wire.wire_read(at, room, 0):
                break
            time.sleep(0.002)
    return bytes(got)


def refused(what, name, host, error, **more):
    server = Server(name, echo, **more)
    at = opened(host, server.port)
    check(what, wire.wire_state(at) == FAILED and wire.wire_error(at) == error, said(at))
    check("   and nothing goes to it", wire.wire_send(at, b"secret", 6) == 0)
    wire.wire_close(at)


def main():
    certificate("root", None, "A root", ABOVE, until=3650)
    certificate("middle", "root", "Between", ABOVE, until=1000)
    certificate("strange-root", None, "Another root", ABOVE, until=3650)
    certificate("strange", "strange-root", "Another between", ABOVE, until=1000)
    leaf("good", "localhost")
    leaf("other", "elsewhere.example")
    leaf("stranger", "localhost", by="strange")
    leaf("old", "localhost", since=-90, until=-1)
    leaf("fresh", "localhost", since=0.5)
    leaf("early", "localhost", since=3)
    leaf("alone", "localhost", by=None)

    check("nothing before it starts", wire.wire_open(b"localhost", 1, 1) == -1 and wire.wire_state(1) == FAILED)
    roots = (WORK / "root.pem").read_bytes() + b"\0"
    check("starts", wire.wire_start(roots, len(roots)) == 0)

    server = Server("good", echo, (ssl.TLSVersion.TLSv1_2, ssl.TLSVersion.TLSv1_3))
    began = time.monotonic()
    at = opened("localhost", server.port)
    check("a server one may trust", wire.wire_state(at) == OPEN, f"{said(at)}, {(time.monotonic() - began) * 1000:.0f} ms")
    wire.wire_send(at, b"hello", 5)
    check("bytes come back", read(at, 5) == b"hello")
    large = os.urandom(50000)
    check("50 KB at once", wire.wire_send(at, large, len(large)) == 1 and read(at, len(large)) == large)
    more = b"".join(large for _ in range(40))
    got = bytearray()
    for start in range(0, len(more), 20000):
        part = more[start:start + 20000]
        while not wire.wire_send(at, part, len(part)):
            got += read(at, 4096, 0.05)
    got += read(at, len(more) - len(got), 20)
    check("2 MB there and back", bytes(got) == more, f"{len(got)} bytes")
    check("too much at once is not taken", wire.wire_send(at, more, 70000) == 0)
    wire.wire_close(at)
    check("a closed one is no more", wire.wire_send(at, b"x", 1) == 0 and wire.wire_state(at) == FAILED)

    again = opened("localhost", server.port)
    check("the second time it is known", wire.wire_state(again) == OPEN and server.resumed == [False, True], str(server.resumed))
    wire.wire_close(again)

    many = [opened("localhost", server.port) for _ in range(6)]
    check("six at once", all(wire.wire_state(one) == OPEN for one in many))
    check("and not seven", wire.wire_open(b"localhost", server.port, 1) == -1)
    for number, one in enumerate(many):
        wire.wire_send(one, bytes([number]) * 9000, 9000)
    check("each has its own bytes", all(read(one, 9000) == bytes([number]) * 9000 for number, one in enumerate(many)))
    for one in many:
        wire.wire_close(one)
    time.sleep(0.2)

    farewell = Server("good", lambda one: (one.sendall(b"last words" * 1000), one.unwrap(), one.close()))
    at = opened("localhost", farewell.port)
    until = time.monotonic() + 5
    while wire.wire_state(at) == OPEN and time.monotonic() < until:
        time.sleep(0.01)
    check("what came before the end is still there", wire.wire_state(at) == ENDED and read(at, 10000) == b"last words" * 1000, said(at))
    wire.wire_close(at)

    kept = []
    sink = Server("good", lambda one: kept.append(one.recv(100)))
    at = opened("localhost", sink.port)
    wire.wire_send(at, b"goodbye", 7)
    wire.wire_close(at)
    time.sleep(0.5)
    check("what was sent before a close leaves", kept == [b"goodbye"], str(kept))

    def cut(one):
        one.recv(1)
        raw = socket.socket(fileno=os.dup(one.fileno()))
        raw.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, b"\1\0\0\0\0\0\0\0")
        one.close()
        raw.close()
    at = opened("localhost", Server("good", cut).port)
    wire.wire_send(at, b"x", 1)
    time.sleep(0.4)
    check("one that is cut", wire.wire_state(at) >= ENDED, said(at))
    wire.wire_close(at)

    refused("a certificate of another name", "other", "localhost", NOT_TRUSTED)
    refused("one signed by a stranger", "stranger", "localhost", NOT_TRUSTED)
    refused("one signed by itself", "alone", "localhost", NOT_TRUSTED)
    refused("one that is over", "old", "localhost", CLOCK)
    refused("one of the day after tomorrow", "early", "localhost", CLOCK)
    at = opened("localhost", Server("fresh", echo).port)
    check("one of this evening, for a clock without its zone", wire.wire_state(at) == OPEN, said(at))
    wire.wire_close(at)
    refused("a server of TLS 1.3 alone", "good", "localhost", BROKEN, versions=(ssl.TLSVersion.TLSv1_3, ssl.TLSVersion.TLSv1_3))

    at = opened("localhost", 9)
    check("nobody there", wire.wire_error(at) == NO_NETWORK, said(at))
    wire.wire_close(at)
    at = opened("no-such-name.invalid", 443)
    check("no such name", wire.wire_error(at) == NO_NETWORK, said(at))
    wire.wire_close(at)
    at = opened("localhost", Server(None, lambda one: one.sendall(b"HTTP/1.1 400 Bad Request\r\n\r\n")).port)
    check("a server without TLS", wire.wire_state(at) == FAILED, said(at))
    wire.wire_close(at)
    at = opened("localhost", Server(None, echo).port, secure=0)
    wire.wire_send(at, b"plain", 5)
    check("without TLS, for a trial", read(at, 5) == b"plain")
    wire.wire_close(at)

    room = ctypes.create_string_buffer(20)
    words = base64.b64encode(os.urandom(16))
    wire.wire_accept(words, len(words), room)
    check("the answer to a WebSocket's key", room.raw == hashlib.sha1(words + b"258EAFA5-E914-47DA-95CA-C5AB0DC85B11").digest())
    check("chance", wire.wire_random(room, 20) == 1 and room.raw != bytes(20))

    wire.wire_stop()
    check("stops, and starts again", wire.wire_start(roots, len(roots)) == 0)
    at = opened("localhost", server.port)
    check("   and works", wire.wire_state(at) == OPEN, said(at))
    wire.wire_stop()

    for shown in map(Path, sys.argv[2:]):
        good = subprocess.run([OPENSSL, "verify", "-CAfile", HERE / "roots.pem", "-no-CApath", "-no-CAstore", "-untrusted", shown, shown], capture_output=True, text=True)
        check(f"the roots know {shown.name}", good.returncode == 0, good.stdout.strip() + good.stderr.strip())
    print(f"DONE {wrong} wrong")
    return wrong != 0


sys.exit(main())
