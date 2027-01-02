#!/usr/bin/env python3
"""net.py OPENSSL DESK WORLD: the network of the consoles (Desk online) against an invented homeserver and an invented
village, over TLS, that answer well, badly and not at all. Without a network: net.sh runs it in scripts/box.sh."""
import base64
import hashlib
import json
import os
import queue
import socket
import ssl
import struct
import subprocess
import sys
import tempfile
import threading
import time
from pathlib import Path

OPENSSL, DESK, WORLD = sys.argv[1], sys.argv[2], sys.argv[3]
WORK = Path(tempfile.mkdtemp())
TOKEN, OPEN, PASSWORD = "syt_invented_SECRETofADA", "openid.invented-0000", 'invented "password" é \\'
ME, BOB, CY = "@ada:gocosmos.org", "@bob:gocosmos.org", "@cy:gocosmos.org"
wrong = 0


def check(what, good, more=""):
    global wrong
    wrong += not good
    print(("OK    " if good else "WRONG ") + what + (f": {more}" if not good else ""), flush=True)


def certificate(name):
    """One root, and a certificate of localhost by it."""
    def run(*words):
        subprocess.run([OPENSSL, *words], check=True, capture_output=True, cwd=WORK)
    run("req", "-x509", "-newkey", "ec", "-pkeyopt", "ec_paramgen_curve:secp384r1", "-nodes", "-keyout", f"{name}-root.key", "-out", f"{name}-root.pem",
        "-subj", f"/CN={name}", "-days", "30", "-addext", "keyUsage=critical,keyCertSign")
    (WORK / "ext").write_text("subjectAltName=DNS:localhost\nextendedKeyUsage=serverAuth\n")
    run("req", "-new", "-newkey", "ec", "-pkeyopt", "ec_paramgen_curve:prime256v1", "-nodes", "-keyout", f"{name}.key", "-out", "csr", "-subj", "/CN=localhost")
    run("x509", "-req", "-in", "csr", "-CA", f"{name}-root.pem", "-CAkey", f"{name}-root.key", "-CAcreateserial", "-days", "20", "-extfile", "ext", "-out", f"{name}.pem")


class Server:
    """HTTP/1.1 over TLS. `answer(server, one, method, path, headers, body)` gives (status, headers, body), or None when it did it all."""

    def __init__(self, name, answer, wanted="good"):
        self.context = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        self.context.load_cert_chain(WORK / f"{wanted}.pem", WORK / f"{wanted}.key")
        self.name, self.answer, self.asked, self.lines, self.chunked, self.hasty = name, answer, [], 0, False, False
        self.listening = socket.create_server(("127.0.0.1", 0))
        self.port = self.listening.getsockname()[1]
        threading.Thread(target=self.serve, daemon=True).start()

    @property
    def address(self):
        return f"https://localhost:{self.port}"

    def serve(self):
        while True:
            one, _ = self.listening.accept()
            threading.Thread(target=self.meet, args=(one,), daemon=True).start()

    def meet(self, one):
        try:
            one = self.context.wrap_socket(one, server_side=True)
            self.lines += 1
            stream = one.makefile("rb")
            while first := stream.readline():
                method, path, _ = first.decode().split(" ")
                headers = {}
                while (line := stream.readline()) not in (b"\r\n", b""):
                    key, _, value = line.decode("latin-1").partition(":")
                    headers[key.lower()] = value.strip()
                body = stream.read(int(headers.get("content-length", 0)))
                self.asked.append((method, path, headers, body))
                said = self.answer(self, one, method, path, headers, body)
                if said is None:
                    return
                status, more, text = said
                text = text if isinstance(text, bytes) else (text if isinstance(text, str) else json.dumps(text)).encode()
                head = f"HTTP/1.1 {status} Whatever\r\n" + "".join(f"{key}: {value}\r\n" for key, value in more.items())
                if self.chunked:
                    parts = [text[at:at + 700] for at in range(0, len(text), 700)]
                    sent = head.encode() + b"Transfer-Encoding: chunked\r\n\r\n" + b"".join(b"%x;a=b\r\n%s\r\n" % (len(part), part) for part in parts) + b"0\r\nX-After: 1\r\n\r\n"
                    for at in range(0, len(sent), 333):     # cut anywhere
                        one.sendall(sent[at:at + 333])
                else:
                    one.sendall(head.encode() + f"Content-Length: {len(text)}\r\n\r\n".encode() + text)
                if self.hasty:
                    one.close()
                    return
        except (OSError, ValueError):
            pass


# --- the homeserver ---

plans = {"login": (200, {"user_id": ME, "access_token": TOKEN}), "whoami": (200, {"user_id": ME}), "openid": (200, {"access_token": OPEN, "expires_in": 3600}), "logout": (200, {})}
NAMES = {ME: "Ada", BOB: "Bob  the\u202e builder", CY: "字 Cy 😀"}


def homeserver(server, one, method, path, headers, body):
    def plan(name):
        status, said = plans[name]
        more = {"Location": f"{elsewhere.address}/"} if 300 <= status < 400 else {}
        return status, {"Content-Type": "application/json", **more}, said
    if path == "/_matrix/client/v3/login":
        return plan("login")
    if headers.get("authorization") != "Bearer " + TOKEN:
        return 401, {}, {"errcode": "M_UNKNOWN_TOKEN"}
    if path == "/_matrix/client/v3/account/whoami":
        return plan("whoami")
    if path == "/_matrix/client/v3/user/%40ada%3Agocosmos.org/openid/request_token" and method == "POST" and body == b"{}":
        return plan("openid")
    if path.startswith("/_matrix/client/v3/profile/"):
        user = path.rsplit("/", 1)[1].replace("%40", "@").replace("%3A", ":")
        return 200, {}, {"displayname": NAMES.get(user), "avatar_url": "mxc://gocosmos.org/" + user[1:4]}
    if path.startswith("/_matrix/client/v1/media/thumbnail/gocosmos.org/"):
        return 200, {"Content-Type": "image/png"}, PNG
    if path == "/_matrix/client/v3/logout" and method == "POST":
        return plan("logout")
    if path.startswith("/_matrix/client/v3/rooms/!hall%3Agocosmos.org/"):
        return room(method, path.removeprefix("/_matrix/client/v3/rooms/!hall%3Agocosmos.org/"), body)
    if path == "/_matrix/client/v3/join/!hall%3Agocosmos.org" and method == "POST":
        hall["in"] = True
        return 200, {}, {"room_id": HALL}
    return 404, {}, {}


# --- the room of a map ---

HALL = "!hall:gocosmos.org"
hall = {"in": True, "says": [], "refuses": 0}


def say(who, body, **more):
    hall["says"].append({"type": "m.room.message", "event_id": f"$e{len(hall['says'])}", "sender": who, "origin_server_ts": 1798650000000 + len(hall["says"]), "content": {"msgtype": "m.text", "body": body, **more}})
    return hall["says"][-1]


def room(method, path, body):
    """The end of the room is the number of its messages."""
    path, _, asked = path.partition("?")
    asked = dict(one.split("=", 1) for one in asked.split("&") if one)
    if not hall["in"]:
        return 403, {}, {"errcode": "M_FORBIDDEN"}
    if path == "state/m.room.name":
        return 200, {}, {"name": "The hall"}
    if path == "messages":
        state = [{"type": "m.room.member", "state_key": who, "content": {"displayname": name}} for who, name in ((BOB, "Bob"), (CY, "Cy"), ("bad", None))]
        if asked["dir"] == "b":
            return 200, {}, {"start": f"t{len(hall['says'])}", "end": "t0", "chunk": hall["says"][::-1][:int(asked["limit"])], "state": state}
        at = int(asked["from"][1:])
        return 200, {}, {"start": asked["from"], "end": f"t{len(hall['says'])}", "chunk": hall["says"][at:], "state": state}
    if method == "PUT" and path.startswith("send/m.room.message/"):
        if hall["refuses"]:
            return hall["refuses"], {}, {"errcode": "M_LIMIT_EXCEEDED"}
        content = json.loads(body)
        return 200, {}, {"event_id": say(ME, content["body"])["event_id"]}
    return 404, {}, {}


def wav(seconds, rate=16000, loud=20000, more=b"", size=None):
    data = b"".join(struct.pack("<h", loud if at % 80 < 40 else -loud) for at in range(int(seconds * rate)))
    return b"RIFF" + struct.pack("<I", 36 + len(data)) + b"WAVEfmt " + struct.pack("<IHHIIHH", 16, 1, 1, rate, 2 * rate, 2, 16) + more + b"data" + struct.pack("<I", len(data) if size is None else size) + data


PNG = base64.b64decode("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==")

# --- the village ---

CHANGED = {"maps": {"1": {"put": [["m1", "commerce.market-stall", 30, 27]], "gone": ["533"]}}, "taken": [], "houses": {"100716": ["buildings.house-medium", 79, 13]}, "paint": {}, "lying": {}, "soil": {}, "animals": None}
WELCOME = {"t": "welcome", "you": ME, "rooms": {}, "speech": True, "furniture": {"1": {"put": [["m1", "commerce.market-stall", 22, 27]], "gone": ["533"]}}, "parcels": {"100715": BOB},
           "houses": {"100715": ["buildings.house-medium", 67, 13]}, "paint": {"1": {"ground": {"dirt-path": [22, 22, 4]}, "walls": {}}}, "music": None, "film": None,
           "items": {"lying": {"1": [["h1", "apple", 3, 27, 26]]}, "soil": {}, "buried": [], "bag": {}, "on": {"head": "cap.blue"}}, "body": None, "animals": None}


class Socket:
    def __init__(self, one):
        self.one, self.heard, self.open = one, queue.Queue(), True

    def frame(self, kind, data, last=True, mask=False):
        size = len(data)
        head = bytes([(0x80 if last else 0) | kind]) + (bytes([size]) if size < 126 else b"\x7e" + struct.pack(">H", size) if size < 65536 else b"\x7f" + struct.pack(">Q", size))
        self.one.sendall(head + data)

    def tell(self, message):
        self.frame(1, json.dumps(message).encode())

    def listen(self):
        stream = self.one.makefile("rb")
        try:
            while head := stream.read(2):
                kind, size = head[0] & 15, head[1] & 127
                assert head[1] & 0x80, "what a client sends is mixed"
                size = struct.unpack(">H", stream.read(2))[0] if size == 126 else struct.unpack(">Q", stream.read(8))[0] if size == 127 else size
                mask = stream.read(4)
                data = bytes(letter ^ mask[at & 3] for at, letter in enumerate(stream.read(size)))
                self.heard.put((kind, data))
                if kind == 8:
                    break
        except OSError:
            pass
        self.open = False
        self.heard.put((None, b""))

    def next(self, kind=1, wait=8):
        until = time.monotonic() + wait
        while True:
            try:
                got, data = self.heard.get(timeout=max(0.01, until - time.monotonic()))
            except queue.Empty:
                return None
            if got is None:
                return None
            if got == kind:
                return json.loads(data) if kind == 1 else data


sockets = queue.Queue()
spoiled = []


def village(server, one, method, path, headers, body):
    if path == "/village/homeserver":
        return 200, {}, matrix.address + "\n"
    if path == "/village/live?furniture":
        return 200, {"Date": "Thu, 31 Dec 2026 04:25:37 GMT"}, CHANGED
    if path == "/village/live" and headers.get("upgrade") == "websocket":
        if headers.get("origin") != server.address:
            return 403, {}, ""
        why = spoiled.pop(0) if spoiled else ""
        if why == "403":
            return 403, {}, "no"
        accept = base64.b64encode(hashlib.sha1((headers["sec-websocket-key"] + ("x" if why == "key" else "") + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11").encode()).digest()).decode()
        one.sendall(f"HTTP/1.1 101 Switching Protocols\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Accept: {accept}\r\n\r\n".encode())
        made = Socket(one)
        if not why:
            sockets.put(made)
        made.listen()
        return None
    return 404, {}, ""


class Game:
    """`Desk online`, its lines as they come."""

    def __init__(self, site, roots="good", kept="kept.json"):
        self.seen = []
        self.process = subprocess.Popen([DESK, "online", site + "/village/", WORLD, WORK / f"{roots}-root.pem", WORK / kept], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        self.coming = queue.Queue()
        threading.Thread(target=lambda: [self.coming.put(line.rstrip("\n")) for line in self.process.stdout], daemon=True).start()

    def type(self, line):
        self.process.stdin.write(line + "\n")
        self.process.stdin.flush()

    def until(self, start, wait=12):
        """The next line that begins so, or None."""
        end = time.monotonic() + wait
        while True:
            try:
                line = self.coming.get(timeout=max(0.01, end - time.monotonic()))
            except queue.Empty:
                return None
            self.seen.append(line)
            if line.startswith(start):
                return line

    def ask(self, line, start):
        self.type(line)
        return self.until(start)

    def quit(self):
        self.type("quit")
        try:
            return self.process.wait(8)
        except subprocess.TimeoutExpired:
            self.process.kill()
            return "killed"


def people(game):
    game.type("people")
    found = {}
    while (line := game.until("pe", 3)) not in ("people.", None):
        parts = line[7:].split(" | ")
        found[parts[0]] = parts[1:]
    return found


def kept_token():
    return TOKEN in (WORK / "kept.json").read_text()


def guest():
    game = Game(site.address)
    check("starts", game.until("ready") == "ready")
    check("a guest", game.until("state") == "state guest |  |  | 0")
    game.until("redrawn", 5)
    time.sleep(0.3)
    check("what members furnished is there", game.ask("piece 1 m1", "piece") == "piece commerce.market-stall 30 27")
    check("and the houses they built", game.ask("house 100716", "house") == "house True")
    check("nobody was asked with a name", not matrix.asked)
    # Signing in, badly
    check("one of another server", game.ask("in ada:elsewhere.org x", "in:") == "in: Only accounts of gocosmos.org can sign in here.")
    check("   whose password went nowhere", not matrix.asked)
    plans["login"] = (403, {"errcode": "M_FORBIDDEN"})
    check("a wrong password", game.ask("in ada x", "in:") == "in: Wrong username or password.")
    plans["login"] = (429, {"errcode": "M_LIMIT_EXCEEDED", "retry_after_ms": 4200})
    check("too many tries", game.ask("in ada x", "in:") == "in: Too many tries. Wait 5 seconds.")
    plans["login"] = (502, "<html>")
    check("the homeserver is away", game.ask("in ada x", "in:") == "in: The chat's server does not answer. Try again.")
    plans["login"] = (307, {})
    check("one that sends elsewhere", game.ask("in ada x", "in:") == "in: The chat's server does not answer. Try again.")
    check("   is not followed", not elsewhere.asked)
    plans["login"] = (200, {"user_id": ME, "access_token": "two\r\nlines"})
    check("a token that is none", game.ask("in ada x", "in:") == "in: Sign-in failed. Try again.")
    check("and nothing was kept", not (WORK / "kept.json").exists())
    plans["login"] = (200, {"user_id": ME, "access_token": TOKEN})
    return game


def member(game):
    matrix.asked.clear()
    check("signs in", game.ask("in  Ada " .replace("  ", " ").strip() + " " + PASSWORD, "in:") == "in: ")
    method, path, headers, body = matrix.asked[0]
    check("with what was typed", json.loads(body) == {"type": "m.login.password", "identifier": {"type": "m.id.user", "user": "ada"}, "password": PASSWORD, "initial_device_display_name": "Cosmos village"}, body)
    kept = json.loads(json.loads((WORK / "kept.json").read_text())["village.account"])
    check("keeps the three things, and no password", kept == {"userId": ME, "accessToken": TOKEN, "homeserverUrl": matrix.address}, kept)
    line = sockets.get(timeout=10)
    hello = line.next()
    check("says hello, with the token that opens nothing", hello == {"t": "hello", "token": OPEN, "map": "1", "x": hello["x"], "y": hello["y"], "f": 0, "n": 1}, hello)
    line.tell(WELCOME)
    line.tell({"t": "here", "n": 1, "map": "1", "players": [5]})     # which fails, and changes nothing of the connection
    line.tell({"t": "here", "n": 1, "map": "1", "players": [{"id": BOB, "x": 28, "y": 25, "f": 1, "w": {"hand": "shovel"}}, {"id": CY, "x": 23.25, "y": 24, "f": 2, "z": 40, "g": True}, {"id": "bad"}, None]})
    check("is there", (game.until("state live") or "").startswith("state live | Ada | " + ME), game.seen[-5:])
    time.sleep(0.8)
    there = people(game)
    check("the others, by their names", there.get(BOB, [""])[0] == "Bob the builder" and there.get(CY, [""])[0] == "字 Cy 😀", there)
    check("where they are, and how", there.get(BOB, [0] * 5)[1:] == ["28 25 1", "a picture", '{"hand":"shovel"}', "alive"] and there.get(CY, [0] * 5)[1] == "23.25 24 2" and there[CY][4] == "ghost", there)
    check("what the server says of the furniture is newer", game.ask("piece 1 m1", "piece") == "piece commerce.market-stall 22 27")
    check("as of the houses", game.ask("house 100716", "house") == "house False" and game.ask("house 100715", "house") == "house True")
    line.tell({"t": "furniture", "map": "1", "put": [["m1", "commerce.market-stall", 24, 27]], "gone": []})
    time.sleep(0.3)
    check("somebody moves a piece", game.ask("piece 1 m1", "piece") == "piece commerce.market-stall 24 27")
    line.tell({"t": "move", "id": BOB, "x": 28.25, "y": 25, "f": 3})
    line.tell({"t": "leave", "id": CY})
    time.sleep(0.3)
    there = people(game)
    check("one walks, with what they hold, and one leaves", CY not in there and there[BOB][1] == "28.25 25 3" and there[BOB][3] == '{"hand":"shovel"}', there)
    for said in ({"t": "did", "id": BOB, "do": "dig", "key": "shovel", "to": [[28, 26]]}, {"t": "thrown", "map": "1", "id": "f1", "key": "stick", "from": [28, 25], "to": [30, 25], "ms": 300, "by": BOB}, {"t": "tells", "id": BOB, "text": "Once"},
                 {"t": "lying", "map": "1", "put": [["h2", "stick", 1, 24, 27]], "gone": ["h1"], "by": BOB}, {"t": "soil", "map": "1", "put": [["s1", "sunflower", 28, 28, 0]], "gone": []}, {"t": "wears", "id": BOB, "on": {"head": "cap.blue"}},
                 {"t": "painted", "map": "1", "ground": {"dirt-path": [20, 26, 5]}, "walls": {}}, {"t": "says", "map": "1", "piece": "m1", "text": "Fresh!"}, {"t": "bag", "bag": {}, "on": {}}, {"t": "used", "id": BOB, "piece": "m1"},
                 {"t": "parcels", "parcels": {"100715": ME}}, {"t": "houses", "houses": {}}, {"t": "done", "id": BOB, "got": {"apple": 1}}, {"t": "buried", "at": [["1", 40, 26]]}, {"t": "unheard-of"}, {"t": "level", "id": BOB, "skill": "dig", "level": 2}):
        line.tell(said)
    line.frame(1, b"{ no json")
    line.frame(1, b"[1, 2]")
    line.frame(2, b"\0\0\0\1sound")
    line.frame(9, b"there?")
    check("answers a ping", line.next(10) == b"there?")
    big = json.dumps({"t": "wears", "id": BOB, "on": {"hand": "shovel"}, "more": "é" * 200000}).encode()
    line.frame(1, big[:100001], last=False)
    line.frame(9, b"")
    line.frame(0, big[100001:250000], last=False)
    line.frame(0, big[250000:])
    time.sleep(0.6)
    check("a long message in three parts, a ping in between", people(game)[BOB][3] == '{"hand":"shovel"}', people(game))
    before = len(game.seen)
    where = game.ask("where", "where").split()
    game.ask("step left", "step")
    moved = line.next()
    check("a step is told", moved is not None and moved["t"] == "move" and moved["x"] == float(where[2]) - 0.25, (moved, where))
    game.ask("map 2", "map 2")
    asked = line.next()
    while asked and asked["t"] == "move":
        asked = line.next()
    check("a door too", asked is not None and (asked["t"], asked["map"], asked["n"]) == ("map", "2", 2), asked)
    line.tell({"t": "here", "n": 2, "map": "2", "players": []})
    line.tell({"t": "indoors", "indoors": {"5": [CY]}})
    time.sleep(0.4)
    check("nobody there", people(game) == {})
    before_bag = game.ask("bag", "bag")
    check("a bag with nothing in it", before_bag == "bag on Bag | Bag* | Build | Chat | Close", before_bag)
    line.tell({"t": "bag", "bag": {"apple": 3, "stick": 1}, "on": {}})
    time.sleep(0.3)
    game.ask("bag", "bag")
    game.ask("bag", "bag")
    game.ask("yes", "bag on")
    while (asked := line.next(1)) is not None and asked["t"] != "item":
        pass
    check("what is in it is asked for", game.ask("shown", "bag on").startswith("bag on Eat | Bag* | Build | Chat | Close | Apple, 3 of them* | Stick | Eat"), game.seen[-1])
    game.ask("yes", "bag on")
    asked = line.next()
    check("a thing is used: the question says what it is", asked == {"t": "item", "map": "2", "do": "use", "key": "apple", "n": asked and asked.get("n")} and asked["n"] > 0, asked)
    check("   and one waits for the answer", "Eat (off)" in game.ask("shown", "bag on"), game.seen[-1])
    line.tell({"t": "bag", "bag": {"apple": 2, "stick": 1}, "on": {}})
    line.tell({"t": "item", "n": asked["n"]})
    time.sleep(0.3)
    check("   which says what is left", "Apple, 2 of them* | Stick | Eat | " in game.ask("shown", "bag on"), game.seen[-1])
    check("it closes", game.ask("bag", "bag") == "bag closed", game.seen[-1])
    check("from an empty hand to the first thing", game.ask("next 1", "held") == "held apple | bag", game.seen[-1])
    asked = line.next()
    check("   which is asked for", asked and (asked["do"], asked["key"]) == ("wear", "apple"), asked)
    check("   and on, before the answer", game.ask("next 1", "held") == "held stick | bag", game.seen[-1])
    line.tell({"t": "bag", "bag": {"apple": 1, "stick": 1}, "on": {"hand": "apple"}})
    line.tell({"t": "item", "n": asked["n"]})
    asked = line.next()
    check("   asked for after it", asked and (asked["do"], asked["key"]) == ("wear", "stick"), asked)
    line.tell({"t": "bag", "bag": {"apple": 2, "stick": 1}, "on": {}})
    line.tell({"t": "item", "n": asked["n"]})
    time.sleep(0.3)
    build(game, line)
    chat(game, line)
    errors = [text for text in game.seen if "error" in text]
    check("no error on the way but the one asked for", len(errors) == 1 and "System.Double" in errors[0], errors[:3])
    return line


def build(game, line):
    """Build mode, with a stick: from the bag to the tools, a piece, the map, and back."""
    game.ask("bag", "bag on")
    panel = game.ask("tab 1", "build on")
    check("from the bag to build mode", panel is not None and " | Bag | Build* | Chat | Done | Look* | Move | Remove | " in panel, panel)
    game.ask("yes", "bag closed")
    note = game.ask("note", "note")
    check("a piece, then the map", note == "note True | A: put it there. Hold Y for small steps. B: back.", note)
    asked = None
    for step in ("aim 1 0", "aim 1 0", "aim 0 1", "aim 0 1", "aim -1 0", "aim -1 0"):
        for word in (step, "down", "up"):
            game.type(word)
        asked = line.next(1)
        if asked is not None:
            break
    piece = panel.split(" on ", 1)[1].split(" | ")[0]
    with open(os.path.join(WORLD, "scene.json"), encoding="utf-8") as scene:
        named = next((one["name"] for one in json.load(scene)["buildCatalog"] if asked and one["key"] == asked.get("key")), None)
    check("it is asked for, where one points", named == piece and (asked["t"], asked["map"]) == ("furnish", "2") and asked["n"] > 0, (piece, asked))
    line.tell({"t": "furnish", "n": asked["n"], "error": "taken"})
    time.sleep(0.3)
    note = game.ask("note", "note")
    check("   and a no is said on the map", note is not None and note.startswith("note True | ") and "A: put" not in note, note)
    check("back to the panel", (game.ask("back", "build on") or "").startswith("build on " + piece), game.seen[-1])
    check("   and out", game.ask("back", "bag") == "bag closed", game.seen[-1])


def speaks(line, wait=3):
    """The next line the village is asked to say, past what else is told."""
    while (asked := line.next(1, wait)) is not None and asked["t"] != "speak":
        pass
    return asked


def shown(game):
    """What is on the panel by now: what it said on the way there is passed by."""
    game.type("shown")
    game.ask("where", "where")
    return next(one for one in reversed(game.seen) if not one.startswith("where"))


def chat(game, line):
    """The room of the map: what was said, what one says, and the voices."""
    say(BOB, "Before  you came"), say(CY, "https://a.example/ is it", msgtype="m.emote"), say(BOB, "* edit", **{"m.relates_to": {"rel_type": "m.replace"}})
    say(BOB, "> <@ada:gocosmos.org> what\n> two\n\nan answer", **{"m.relates_to": {"m.in_reply_to": {"event_id": "$e0"}}})
    for odd in (5, None, [], {"type": "m.room.message"}, {"type": "m.room.message", "event_id": "$x", "sender": BOB, "content": 7}, {"type": "m.room.message", "event_id": 8, "sender": BOB, "content": {"body": {}}}):
        hall["says"].append(odd)
    line.tell({"t": "rooms", "rooms": {"2": {"room": HALL, "name": "Hall"}}})
    time.sleep(0.8)
    game.ask("bag", "bag on")
    panel = game.ask("tab -1", "chat on")
    check("the chat is beside the bag", panel is not None and " | Bag | Build | Chat* | Close | " in panel, panel)
    check("   with what was said before one came", " | Bob Before you came | * Cy https://a.example/ is it | Bob an answer | Say something in The hall" in panel, panel)
    check("   which is not read aloud", speaks(line, 0.5) is None and not any(one.startswith("sound") for one in game.seen))
    check("one is on the line to write", panel.startswith("chat on Say something in The hall | "), panel)
    check("   which is asked for", game.ask("yes", "asks") == "asks Say something in The hall | ", game.seen[-1])
    game.type("write  Hello, é 😀 ")
    asked = speaks(line)
    check("what one writes is said, by oneself", asked == {"t": "speak", "n": asked and asked["n"], "who": ME, "text": "Hello, é 😀"}, asked)
    check("   and in the room", hall["says"][-1]["sender"] == ME and hall["says"][-1]["content"]["body"] == "Hello, é 😀", hall["says"][-1])
    line.frame(2, struct.pack(">I", asked["n"]) + wav(0.4))
    check("a voice is heard, a little lower than it came", game.until("sound") == "sound 16000 1 0.400 16000", game.seen[-1])
    check("   to its end", game.until("sound", 3) == "sound over", game.seen[-1])
    check("   once: the room gives the line back", shown(game).count("Ada Hello, é 😀") == 1, game.seen[-1])
    # Two at once, by somebody who is not in the village
    say(BOB, "One"), say(BOB, "Two")
    line.tell({"t": "said", "id": BOB, "map": "2"})
    first, second = speaks(line, 8), speaks(line)
    check("what another writes is said in their voice", first and second and (first["who"], first["text"], second["text"]) == (BOB, "One", "Two"), (first, second))
    check("   and brings their ghost", game.ask("ghosts", "ghosts") == 'ghosts ["@bob:gocosmos.org Bob 2"]', game.seen[-1])
    line.frame(2, struct.pack(">I", second["n"]) + wav(1, more=b"LIST\x03\0\0\0abc\0", size=0xffffffff))
    line.frame(2, struct.pack(">I", first["n"]) + wav(1.5, 22050))
    check("two are heard at once, whichever comes first", [game.until("sound"), game.until("sound")] == ["sound 16000 1 1.000 16000", "sound 22050 1 1.500 16000"], game.seen[-3:])
    game.type("stick 1 0")
    check("reading aloud is a button", (game.until("chat on") or "").startswith("chat on Read aloud"), game.seen[-1])
    game.type("yes")
    check("   that ends it at once", [game.until("sound"), game.until("sound")] == ["sound cut", "sound cut"], game.seen[-3:])
    game.until("chat on")
    say(BOB, "Unheard")
    line.tell({"t": "said", "id": BOB, "map": "2"})
    check("   and nothing more is asked for", speaks(line, 1.5) is None and "Bob Unheard" in shown(game), game.seen[-1])
    check("   which is kept", json.loads((WORK / "kept.json").read_text()).get("village.speech") == "off")
    game.ask("yes", "chat on")
    for n, (bad, why) in enumerate(((b"RIFF", "cut"), (wav(0.1)[:40], "without samples"), (wav(0.1).replace(b"\x10\0data", b"\x08\0data"), "of 8 bits"), (b"", "no sound"), (wav(0.1, 100), "of no rate"))):
        say(BOB, f"Bad {n}")
        line.tell({"t": "said", "id": BOB, "map": "2"})
        asked = speaks(line, 8)
        line.frame(2, struct.pack(">I", asked["n"]) + bad)
        time.sleep(0.15)
        check(f"a wav {why} is passed over", f"Bad {n}" in shown(game) and not any(one.startswith("sound") for one in game.seen[-4:]), game.seen[-4:])
    # A picture, a film, and what cannot be had
    before = len(matrix.asked)
    say(BOB, "cat.png", msgtype="m.image", url="mxc://gocosmos.org/cat", info={"w": 640, "h": 480, "mimetype": "image/png"})
    say(BOB, "film.mp4", msgtype="m.video", url="mxc://gocosmos.org/film", info={"fi.mau.gif": True})
    say(BOB, "gone.png", msgtype="m.image", url="mxc://elsewhere.org/gone")
    line.tell({"t": "said", "id": BOB, "map": "2"})
    speaks(line, 8)
    time.sleep(0.8)
    pictures = sorted(one[1].split("/media/")[1] for one in matrix.asked[before:] if "/media/" in one[1])
    check("the small ones of the pictures are asked for, once, and no film", pictures == ["thumbnail/elsewhere.org/gone?width=320&height=240&method=scale", "thumbnail/gocosmos.org/cat?width=320&height=240&method=scale"], pictures)
    # What the room does not take
    hall["refuses"] = 429
    game.ask("stick -1 0", "chat on Say")
    game.ask("yes", "asks")
    game.type("write Again and again")
    time.sleep(0.6)
    check("a line that is not taken: why", "Too fast: wait a moment." in shown(game), game.seen[-1])
    check("   and it is still there to send", game.ask("yes", "asks") == "asks Say something in The hall | Again and again", game.seen[-1])
    hall["refuses"] = 0
    game.type("leave Again")
    check("   as one leaves it", game.ask("yes", "asks") == "asks Say something in The hall | Again", game.seen[-1])
    game.type("write   ")
    hall["in"] = False
    line.tell({"t": "said", "id": BOB, "map": "2"})
    time.sleep(0.6)
    panel = shown(game)
    check("one put out of the room may ask to be in", "Join The hall to talk here" in panel and "Say something" not in panel, panel)
    for _ in range(9):
        if game.ask("stick 0 1", "chat on").startswith("chat on Join"):
            break
    game.ask("yes", "chat on")
    time.sleep(0.6)
    check("   and is", "Say something in The hall" in shown(game), game.seen[-1])
    game.ask("map 1", "map 1")
    check("elsewhere there is no room", "No room is linked to this place." in shown(game) and "Bob" not in game.seen[-1], game.seen[-1])
    check("   nor ghosts", game.ask("ghosts", "ghosts") == "ghosts []", game.seen[-1])
    check("it closes", game.ask("close", "bag") == "bag closed", game.seen[-1])
    game.ask("map 2", "map 2")
    while (asked := line.next(1, 1)) is not None:
        last = asked
    line.tell({"t": "here", "n": last["n"], "map": "2", "players": []})


def ups_and_downs(game, line):
    line.one.shutdown(socket.SHUT_RDWR)
    line.one.close()
    check("a cut", (game.until("state offline") or "").startswith("state offline"))
    line = sockets.get(timeout=10)
    hello = line.next()
    check("comes back by itself, where one is", hello is not None and hello["t"] == "hello" and hello["map"] == "2", hello)
    line.tell(WELCOME)
    line.tell({"t": "here", "n": hello["n"], "map": "2", "players": []})
    check("   and is there again", game.until("state live") is not None)
    spoiled.extend(["key", "403"])
    line.frame(8, struct.pack(">H", 1012))
    check("a goodbye", game.until("state offline") is not None)
    line = sockets.get(timeout=20)
    check("two bad answers, then a good one", line.next()["t"] == "hello" and not spoiled)
    line.tell(WELCOME)
    line.tell({"t": "here", "n": 4, "map": "2", "players": []})
    line.tell({"t": "bye", "why": "replaced"})
    line.frame(8, struct.pack(">H", 1000) + b"replaced")
    check("open elsewhere", game.until("state elsewhere") is not None, game.seen[-6:])
    time.sleep(1.5)
    check("   which is not taken back", sockets.empty())
    game.type("again")
    line = sockets.get(timeout=10)
    check("   but when one asks", line.next()["t"] == "hello")
    check("leaves", game.quit() == 0)
    check("   with a word to the server", line.next(8) is not None or not line.open)


def how_one_is(game, line):
    def told(**now):
        line.tell({"t": "body", **now})
        time.sleep(0.15)
        return game.ask("body", "body")
    check("how one is comes with the welcome", game.ask("body", "body") == "body Hearts: 3.5 of 5. Food: 60 of 100 | sprints | alive", game.seen[-1])
    game.type("bag")
    check("   and has a panel beside the others", (game.until("bag on") or "").startswith("bag on Bag | Bag* | Build | Chat | You | Close"), game.seen[-1])
    check("   with what to do about it", game.ask("tab -1", "you on") == "you on You | Bag | Build | Chat | You* | Close | Your hearts are coming back.", game.seen[-1])
    check("an empty stomach does not sprint", told(food=0, hearts=3, done={"dig": 13}) == "body Hearts: 1.5 of 5. Food: 0 of 100 | walks | alive", game.seen[-1])
    check("   and is told of it", any(one.startswith("told Your stomach is empty") for one in game.seen[-4:]), game.seen[-4:])
    check("   on the panel too", game.ask("shown", "you on").endswith("| Your stomach is empty: eat, or you lose hearts as you go."), game.seen[-1])
    check("without a heart one is a ghost", told(food=0, hearts=0, done={"dig": 14}) == "body Hearts: 0 of 5. Food: 0 of 100 | walks | ghost", game.seen[-1])
    check("   and is told of it", any(one.startswith("told You have no heart left") for one in game.seen[-4:]), game.seen[-4:])
    check("a meal brings one back", told(food=12, hearts=1, done={"dig": 14}) == "body Hearts: 0.5 of 5. Food: 12 of 100 | sprints | alive", game.seen[-1])
    check("where nobody is hungry none of it is there", told(food=None) == "body none | sprints | alive" and game.ask("shown", "bag") == "bag closed", game.seen[-1])


def beside(game, line):
    """What is beside one: a seat, a fountain, a parcel, an animal, and a piece one takes in hand with a finger."""
    def asked(kind):
        while (one := line.next(1, 3)) is not None and one["t"] != kind:
            pass
        return one
    def answer(one, **more):
        line.tell({"t": one["t"], "n": one["n"], **more})
        time.sleep(0.15)
    def at(x, y):
        game.type(f"put {x} {y}")
        time.sleep(0.3)
        return game.ask("around", "around")
    def go(place):
        game.ask("map " + place, "map " + place)
        line.tell({"t": "here", "n": asked("map")["n"], "map": place, "players": []})
        time.sleep(0.4)
    at(59.5, 38)
    game.ask("push down", "push")
    time.sleep(0.5)
    check("what one faces comes first, flowers", game.ask("around", "around") == "around Smell (Y)", game.seen[-1])
    game.ask("push up", "push")
    time.sleep(0.5)
    check("   then the sign of a parcel", game.ask("around", "around") == "around Parcel 7 (Y)", game.seen[-1])
    game.type("beside")
    card = game.until("place on") or ""
    check("   what one may do with it", card.startswith("place on Claim this parcel | Close | Claim this parcel"), card)
    check("   what goes on around does not close it", game.ask("step left", "step") == "step True" and time.sleep(0.5) is None and game.ask("shown", "place on") == card, game.seen[-2:])
    game.type("yes")
    claim = asked("claim")
    check("   it is claimed", claim and claim["id"] == "100720" and "Claim this parcel (off)" in (game.until("place on") or ""), (claim, game.seen[-1]))
    line.tell({"t": "parcels", "parcels": {"100715": BOB, "100720": ME}})
    answer(claim)
    check("   and one's own", game.ask("shown", "place on") == "place on Give it back | Close | Give it back", game.seen[-1])
    check("   given back when one is sure alone", game.ask("yes", "place on") == "place on Cancel | Close | Yes, give it back | Cancel", game.seen[-1])
    check("      or not", game.ask("yes", "place on") == "place on Cancel | Close | Give it back" or "Give it back" in game.seen[-1], game.seen[-1])
    check("   it closes", game.ask("close", "bag") == "bag closed", game.seen[-1])
    line.tell({"t": "parcels", "parcels": {"100715": BOB, "100720": ME}})
    time.sleep(0.2)
    check("   and does not come back by itself", game.ask("shown", "bag") == "bag closed", game.seen[-1])
    check("the house of another", at(71.5, 19.5) == "around Bob the builder's house (Y)", game.seen[-1])
    check("   which one may enter", "| Go in" in (game.ask("beside", "place on") or ""), game.seen[-1])
    game.ask("close", "bag")

    # The cat of the lounge, awake or not, at one of its places
    go("3")
    for x, y in ((4.5, 7), (8.5, 5.25), (2.25, 12.25), (17.25, 12.75)) * 5:
        if at(x, y + 1) == "around Cat (Y)":
            break
    check("an animal", game.seen[-1] == "around Cat (Y)", game.seen[-5:])
    game.type("beside")
    cat = game.until("animal on") or ""
    check("   one may pet", cat.startswith("animal on Pet | Close | ") and cat.endswith(" | Pet"), cat)
    game.type("yes")
    pet = asked("animal")
    check("   which is asked for", pet and (pet["map"], pet["id"], pet["do"]) == ("3", "cat-2", "pet"), pet)
    answer(pet, error="later")
    check("   and may have had enough", game.until("told") == "told Not again so soon." and game.ask("shown", "bag") == "bag closed", game.seen[-2:])

    # No animal is in the cinema at any hour
    go("6")
    check("nothing beside one", at(11, 18) == "around nothing" and game.ask("beside", "beside") == "beside False", game.seen[-2:])
    check("a seat", at(10, 14) == "around Sit (Y)", game.seen[-1])
    check("   without a panel", game.ask("beside", "beside") == "beside True" and game.until("bag") == "bag closed", game.seen[-2:])
    sit = asked("sit")
    check("   the nearest is asked for", sit and (sit["map"], sit["id"], sit["at"]) == ("6", "300577", 0), sit)
    check("   not taken before the answer", game.ask("seat", "seat") == "seat null | there", game.seen[-1])
    answer(sit)
    check("   then one sits", game.ask("seat", "seat") == 'seat {"id":"300577","place":0} | there' and game.ask("around", "around") == "around Stand up (Y)", game.seen[-2:])
    game.ask("beside", "beside")
    sit = asked("sit")
    check("   and stands up", sit and sit.get("id") is None and game.ask("seat", "seat") == "seat null | there", (sit, game.seen[-1]))
    answer(sit)
    at(10, 14.25)
    game.ask("step up", "step")
    check("while one walks", game.ask("around", "around") == "around Sit (Y)" and game.ask("beside", "beside") == "beside True", game.seen[-3:])
    sit = asked("sit")
    check("   one is taken to it at the end of the step", sit and sit["id"] == "300577", sit)
    answer(sit, error="taken")
    check("   and told when somebody was faster", game.until("told") == "told Somebody was faster: that seat is taken." and game.ask("seat", "seat") == "seat null | there", game.seen[-3:])
    line.tell({"t": "here", "n": 99, "map": "6", "players": []})
    check("something to use", at(11, 17) == "around Look (Y)" and game.ask("beside", "beside") == "beside True", game.seen[-3:])
    use = asked("use")
    check("   which is used", use and (use["map"], use["id"]) == ("6", "300599"), use)

    at(10, 14)
    game.type("click 9.5 14.5")
    check("a finger on what belongs to its place", game.until("piece on") == "piece on Sit | Close | That belongs to this place: it stays there. | Sit | Move (off) | Delete (off)", game.seen[-1])
    game.ask("close", "bag")
    go("2")
    at(4, 8)
    game.type("click 3.5 6.5")
    box = game.until("piece on") or ""
    check("a finger on a sofa", box == "piece on Sit | Close | Sit | Move | Delete", box)
    game.ask("stick 1 0", "piece on")
    check("   takes it in hand", game.ask("yes", "bag") == "bag closed" and game.ask("note", "note") == "note True | A: put it there. Hold Y for small steps. B: let go of it.", game.seen[-3:])
    check("   where nothing else is offered", game.ask("around", "around") == "around nothing", game.seen[-1])
    for word in ("aim 1 0", "aim 1 0", "aim 0 1 slow", "down", "up"):
        game.type(word)
    move = asked("furnish")
    check("   and puts it elsewhere", move and (move["do"], move["id"], move["x"], move["y"]) == ("move", "942", 5, 6.25), move)
    answer(move, error="way")
    check("   or hears why not", game.until("told") == "told That would block the way in." and (game.ask("note", "note") or "").startswith("note True"), game.seen[-3:])
    game.type("back")
    check("   or lets go of it", game.ask("note", "note") == "note False | ", game.seen[-1])
    game.type("click 3.5 6.5")
    game.until("piece on")
    for _ in range(2):
        game.ask("stick 1 0", "piece on")
    game.type("yes")
    gone = asked("furnish")
    check("   or has it taken away", gone and (gone["do"], gone["id"]) == ("erase", "942") and "Delete (off)" in (game.until("piece on") or ""), (gone, game.seen[-1]))
    answer(gone, error="seated")
    check("      unless somebody is on it", " | Somebody sits on it. | " in (game.ask("shown", "piece on") or ""), game.seen[-1])
    check("   it closes", game.ask("close", "bag") == "bag closed", game.seen[-1])


def another_evening():
    matrix.asked.clear()
    matrix.chunked, site.chunked, matrix.hasty = True, True, True
    game = Game(site.address)
    line = sockets.get(timeout=15)
    check("the next time one is in at once, whatever the answers are cut in", line.next()["t"] == "hello" and not [one for one in matrix.asked if one[1].endswith("/login")])
    # This one counts what its members eat
    line.tell({**WELCOME, "body": {"food": 60, "hearts": 7, "done": {"dig": 12}}, "animals": {"now": time.time(), "acts": {}, "fed": {}, "mine": {"cat-2": 4}}})
    line.tell({"t": "here", "n": 1, "map": "1", "players": [{"id": BOB, "x": 28, "y": 25, "f": 1}]})
    time.sleep(1)
    check("and a homeserver that keeps no connection", people(game).get(BOB, [""])[0] == "Bob the builder", game.seen[-5:])
    matrix.chunked, site.chunked, matrix.hasty = False, False, False
    how_one_is(game, line)
    beside(game, line)
    plans["logout"] = (503, "")
    check("cannot sign out while the homeserver is away", game.ask("out", "out:") == "out: The chat's server does not answer. Try again." and kept_token())
    plans["logout"] = (200, {})
    matrix.asked.clear()
    check("signs out", game.ask("out", "out:") == "out: ")
    check("   the homeserver knows", [one[1] for one in matrix.asked if one[0] == "POST"] == ["/_matrix/client/v3/logout"] and matrix.asked[0][2]["authorization"] == "Bearer " + TOKEN)
    check("   and nothing is kept", not kept_token())
    time.sleep(0.5)
    check("   nobody is there, and the furniture is a guest's again", people(game) == {} and game.ask("piece 1 m1", "piece") == "piece commerce.market-stall 30 27")
    game.quit()
    (WORK / "kept.json").write_text(json.dumps({"village.account": json.dumps({"userId": ME, "accessToken": TOKEN, "homeserverUrl": matrix.address})}))
    plans["whoami"] = (401, {"errcode": "M_UNKNOWN_TOKEN"})
    game = Game(site.address)
    check("a token that is over makes a guest", game.until("state refused") is not None and not kept_token())
    game.quit()
    (WORK / "kept.json").write_text('{"village.account": "{\\"userId\\": 5')
    game = Game(site.address)
    check("a file that was cut makes one too", game.until("state guest") is not None)
    game.quit()
    (WORK / "kept.json").unlink()


def strangers():
    strange = Server("strange", village, wanted="strange")
    game = Game(strange.address)
    check("a village nobody vouches for is not asked", game.until("network:") is not None and game.ask("in ada " + PASSWORD, "in:") == "in: The chat's server does not answer. Try again." and not strange.asked, game.seen)
    game.quit()
    before = len(matrix.asked)
    game = Game("https://localhost:9")
    check("no network at all", game.until("ready") and game.ask("in ada x", "in:") == "in: The chat's server does not answer. Try again." and len(matrix.asked) == before)
    game.quit()


certificate("good")
certificate("strange")
matrix, site, elsewhere = Server("matrix", homeserver), Server("site", village), Server("elsewhere", lambda *_: (200, {}, {}))
game = guest()
ups_and_downs(game, member(game))
another_evening()
strangers()
secrets = [one for one in site.asked if TOKEN in str(one) or PASSWORD in str(one) or "authorization" in one[2]]
check("the site never saw the token of the account, nor the password", not secrets)
check("no address has a secret in it", not [one for one in matrix.asked + site.asked if TOKEN in one[1] or OPEN in one[1]])
print(f"DONE {wrong} wrong")
sys.exit(wrong != 0)
