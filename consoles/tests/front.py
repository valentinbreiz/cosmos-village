#!/usr/bin/env python3
"""front.py: a village and a homeserver of a lab on this PC, over TLS, for a console in the sandbox of scripts/box.sh, which has no network.

    front.py relay DIR SITE_PORT HOME_PORT   outside: DIR/site.sock and DIR/home.sock lead to those ports of this PC
    front.py tls DIR                         inside: https://village.lab:9443 and https://matrix.lab:9444 lead to the two sockets

DIR is made by lab.sh. The lab's site wants its own name in Host and in Origin: they are written anew on the way."""
import socket
import ssl
import sys
import threading
from pathlib import Path


def pour(one, other):
    try:
        while data := one.recv(65536):
            other.sendall(data)
    except OSError:
        pass
    for end in (one, other):
        try:
            end.shutdown(socket.SHUT_RDWR)
        except OSError:
            pass


def join(one, other):
    threading.Thread(target=pour, args=(one, other), daemon=True).start()
    pour(other, one)


def serve(listening, meet):
    def loop():
        while True:
            one, _ = listening.accept()
            threading.Thread(target=meet, args=(one,), daemon=True).start()
    threading.Thread(target=loop, daemon=True).start()


def unix(path):
    one = socket.socket(socket.AF_UNIX)
    one.connect(str(path))
    return one


def relay(folder, ports):
    for name, port in ports.items():
        path = folder / f"{name}.sock"
        path.unlink(missing_ok=True)
        listening = socket.socket(socket.AF_UNIX)
        listening.bind(str(path))
        listening.listen()
        serve(listening, lambda one, port=port: join(one, socket.create_connection(("127.0.0.1", port))))


def tls(folder):
    context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    context.load_cert_chain(folder / "lab.pem", folder / "lab.key")
    names = dict(line.split("=") for line in (folder / "names").read_text().split())     # the Host each side wants

    def meet(one, name):
        """Head by head: the bodies pass as they are."""
        try:
            one = context.wrap_socket(one, server_side=True)
            other = unix(folder / f"{name}.sock")
            stream = one.makefile("rb")
            while first := stream.readline():
                lines, size, upgrades = [first], 0, False
                while (line := stream.readline()) not in (b"\r\n", b""):
                    key, _, value = line.partition(b":")
                    key = key.lower()
                    if key == b"host":
                        line = b"Host: " + names[name].encode() + b"\r\n"
                    elif key == b"origin":
                        assert value.strip() == b"https://village.lab:9443", value
                        line = b"Origin: http://" + names[name].encode() + b"\r\n"
                    elif key == b"content-length":
                        size = int(value)
                    elif key == b"upgrade":
                        upgrades = True
                    lines.append(line)
                if first.startswith(b"GET /village/homeserver "):
                    said = b"https://matrix.lab:9444\n"
                    one.sendall(b"HTTP/1.1 200 OK\r\nContent-Length: %d\r\n\r\n%s" % (len(said), said))
                    continue
                other.sendall(b"".join(lines) + b"\r\n" + stream.read(size))
                if upgrades:
                    join(one, other)
                    return
                answer(other, one)
        except (OSError, ValueError):
            pass
        finally:
            one.close()

    def answer(other, one):
        """One whole answer: by its length, or by its chunks."""
        head = b""
        while not head.endswith(b"\r\n\r\n"):
            got = other.recv(1)
            if not got:
                raise OSError
            head += got
        one.sendall(head)
        fields = {line.partition(b":")[0].lower(): line.partition(b":")[2].strip() for line in head.split(b"\r\n")[1:]}

        def pass_on(size):
            while size:
                data = other.recv(min(size, 65536))
                if not data:
                    raise OSError
                one.sendall(data)
                size -= len(data)
        if b"chunked" in fields.get(b"transfer-encoding", b""):
            while True:
                line = b""
                while not line.endswith(b"\r\n"):
                    line += other.recv(1)
                one.sendall(line)
                size = int(line.split(b";")[0], 16)
                pass_on(size + 2)
                if not size:
                    return
        pass_on(int(fields.get(b"content-length", 0)))

    for name, port in (("site", 9443), ("home", 9444)):
        serve(socket.create_server(("127.0.0.1", port)), lambda one, name=name: meet(one, name))


folder = Path(sys.argv[2])
if sys.argv[1] == "relay":
    relay(folder, {"site": int(sys.argv[3]), "home": int(sys.argv[4])})
else:
    tls(folder)
print("ready", flush=True)
threading.Event().wait()
