#!/usr/bin/env python3
"""Friends behind imitated home routers: real programs, real sockets and the rules of Linux, each house in a network of its own. Needs root. docs/far-friends.md
    tools/routers.py meet [ONE OTHER]      two friends behind these routers, with a short match; or all pairs, only until both sit at one table
    tools/routers.py check KIND            what tools/far_check.sh says behind this router
    tools/routers.py mix                   two in one house and two outside: the host goes in the middle, and one outside comes back
Kinds: open, usual, each (another door for every friend), wide (keeps the door open), provider (one address for many), upnp and natpmp (the router opens a door itself; its own kind is "each")"""
import os, subprocess, sys, time, itertools, re
from concurrent.futures import ThreadPoolExecutor

HERE = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEST = f"{HERE}/src/TogetherTest/bin/Release/net10.0/TidebreakWars.TogetherTest"
CODE = "772234"
KINDS = ["open", "wide", "usual", "provider", "each", "upnp", "natpmp"]

def run(line): subprocess.run(line, shell=True, check=True, stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)

class Lab:
    """An internet with a phone book, and houses."""
    def __init__(self, name):
        self.name, self.spaces, self.programs, self.count = name, [], [], 0
        self.net = self.space("net")
        run(f"ip -n {self.net} link add name br0 type bridge; ip -n {self.net} link set br0 up")
        for n in range(20): run(f"ip -n {self.net} addr add 45.9.0.{n + 1}/8 dev br0")
        self.start(self.net, [TEST, "book", "--nodes=20", "--at=45.9.0.1"], "book")

    def space(self, what):
        name = f"tw-{self.name}-{what}"
        subprocess.run(f"ip netns del {name}", shell=True, stderr=subprocess.DEVNULL)
        run(f"ip netns add {name}; ip -n {name} link set lo up")
        self.spaces.append(name)
        return name

    def cable(self, one, name, other, there):
        self.count += 1
        a, b = f"v{self.name}{self.count}a", f"v{self.name}{self.count}b"
        run(f"ip link add {a} type veth peer name {b}; ip link set {a} netns {one} name {name}; ip link set {b} netns {other} name {there}; ip -n {one} link set {name} up; ip -n {other} link set {there} up")

    def outside(self, space, outer=None):
        """Puts a computer or a router on the internet, or behind the provider."""
        self.count += 1
        n = self.count
        self.cable(space, "out", outer or self.net, f"p{n}")
        run(f"ip -n {outer or self.net} link set p{n} master br0")
        if outer: run(f"ip -n {space} addr add 100.64.0.{n}/16 dev out; ip -n {space} route add default via 100.64.255.254")
        else: run(f"ip -n {space} addr add 45.1.0.{n}/8 dev out")
        return f"45.1.0.{n}"

    def house(self, kind, computers=1):
        """The names of the computers in a new house."""
        self.count += 1
        number = self.count
        if kind == "open": space = self.space(f"c{number}"); self.outside(space); return [space]
        outer = None
        if kind == "provider": outer = self.router(self.space(f"isp{number}"), "usual", "100.64.255.254/16"); self.outside(outer)
        router = self.router(self.space(f"r{number}"), {"provider": "usual", "upnp": "each", "natpmp": "each"}.get(kind, kind), "192.168.1.1/24")
        address = self.outside(router, outer)
        if kind in ("upnp", "natpmp"): self.start(router, [sys.executable, __file__, "router", kind, address], "router")
        all = []
        for n in range(computers):
            one = self.space(f"c{number}{n}")
            self.cable(one, "out", router, f"h{n}")
            run(f"ip -n {router} link set h{n} master br0; ip -n {one} addr add 192.168.1.{n + 2}/24 dev out; ip -n {one} route add default via 192.168.1.1")
            all.append(one)
        return all

    def router(self, space, kind, inside):
        run(f"ip -n {space} link add name br0 type bridge; ip -n {space} link set br0 up; ip -n {space} addr add {inside} dev br0; ip netns exec {space} sysctl -qw net.ipv4.ip_forward=1")
        rules = f"""table ip home {{
  chain doors {{ type nat hook prerouting priority -100; {'iifname "out" udp dport 47816 dnat to 192.168.1.2;' if kind == 'wide' else ''} }}
  chain leave {{ type nat hook postrouting priority 100; oifname "out" masquerade {'random,fully-random' if kind == 'each' else ''}; }}
  chain pass {{ type filter hook forward priority 0; policy accept; iifname "out" ct state established,related accept; iifname "out" ct status dnat accept; iifname "out" drop; }}
  chain self {{ type filter hook input priority 0; policy accept; iifname "out" ct state established,related accept; iifname "out" ip protocol != icmp drop; }}
}}"""
        subprocess.run(["ip", "netns", "exec", space, "nft", "-f", "-"], input=rules, text=True, check=True)
        return space

    def start(self, space, command, name):
        log = open(f"/tmp/{space}-{name}.txt", "w")
        one = subprocess.Popen(["ip", "netns", "exec", space, *command], stdout=log, stderr=subprocess.STDOUT)
        one.log = log.name
        self.programs.append(one)
        return one

    def close(self):
        for one in self.programs:
            if one.poll() is None: one.terminate()
        for one in self.programs: one.wait()
        for space in self.spaces: subprocess.run(f"ip netns del {space}", shell=True)

ROOTS = "--roots=45.9.0.1:6881,45.9.0.2:6881"

def meet(one, other, number, plays=True):
    lab = Lab(f"m{number}")
    try:
        home, away = lab.house(one)[0], lab.house(other)[0]
        time.sleep(1)
        common = [f"--code={CODE}", ROOTS, "--router", "--ways", "--ticks=200", "--speed=8", "--people=2", "--computers=1", "--usual-port", "--longest=50"] + ([] if plays else ["--sits"])
        host = lab.start(home, [TEST, "host", *common], "host")
        time.sleep(4)
        guest = lab.start(away, [TEST, "join", *common], "guest")
        for each in (guest, host) if plays else (guest,):
            try: each.wait(60)
            except subprocess.TimeoutExpired: pass
            if guest.returncode: break
        host.terminate()
        a, b = open(host.log).read(), open(guest.log).read()
        table = re.search(r"^(\d+) stage Table", b, re.M)
        prints = [re.search(r"print ([0-9a-f]+)", t) for t in (a, b)]
        if not table: return "–" if "NoWay" in b or "Nobody" in b else "?"
        same = not plays or all(prints) and prints[0][1] == prints[1][1]
        return f"{int(table[1]) / 1000:.1f} s" + ("" if same else " but the match did not end")
    finally: lab.close()

def check(kind):
    lab = Lab("check")
    try:
        home = lab.house(kind)[0]
        time.sleep(1)
        one = lab.start(home, [TEST, "check", ROOTS, "--out=/dev/null"], "check")
        one.wait(60)
        return open(one.log).read()
    finally: lab.close()

def mix():
    """Two in one house, two outside, each behind a router of his own. The host goes at 30 s of the match, somebody outside dies at 60 s and comes back with the same code."""
    lab = Lab("mix")
    try:
        home, (third,), (fourth,) = lab.house("usual", 2), lab.house("usual"), lab.house("provider")
        # Another group in the same house, with another code. Nobody of them may ever sit at the other table.
        strange = lab.house("usual")[0]
        time.sleep(1)
        common = [f"--code={CODE}", ROOTS, "--ways", "--ticks=3000", "--speed=2", "--people=4", "--computers=0", "--usual-port", "--longest=140", "--map=Practice for eight", "--weather=20,10,10,0"]
        other = [f"--code=474321", ROOTS, "--people=2", "--computers=0", "--longest=40", "--sits"]
        programs = {"host": lab.start(home[0], [TEST, "host", *common, "--name=Nour", "--do=600:leave"], "nour")}
        beside = lab.start(home[1], [TEST, "host", *other, "--name=Lena", "--port=47900"], "lena")
        time.sleep(4)
        programs["second"] = lab.start(home[1], [TEST, "join", *common, "--name=Sami"], "sami")
        programs["third"] = lab.start(third, [TEST, "join", *common, "--name=Mei"], "mei")
        dies = lab.start(fourth, [TEST, "join", *common, "--name=Jo", "--key=77"], "jo")
        guest = lab.start(strange, [TEST, "join", *other, "--name=Karim"], "karim")
        for _ in range(900):
            time.sleep(0.1)
            if re.search(r"tick 1[2-9]\d\d", open(programs["third"].log).read()): break
        subprocess.run(["pkill", "-9", "-f", "--", "--name=Jo --key=77"])
        time.sleep(3)
        programs["back"] = lab.start(fourth, [TEST, "join", *common, "--name=Jo", "--key=77"], "jo-again")
        for one in ("second", "third", "back"):
            try: programs[one].wait(120)
            except subprocess.TimeoutExpired: pass
        for name, one in programs.items():
            said = open(one.log).read()
            print(name, *re.findall(r"stage \w+.*|news \w+ \d+|friend .*: (?:is|goes|no way).*|.*print \w+", said), sep="\n    ")
        prints = {re.search(r"print (\w+)", open(programs[n].log).read())[1] for n in ("second", "third", "back")}
        apart = "stage Table" in open(guest.log).read()
        print("MIX PASS" if len(prints) == 1 and apart else f"MIX FAIL {prints} {apart}")
    finally: lab.close()

def router(kind, address):
    """A small program on the router that opens doors when somebody of the house asks."""
    import socket, struct, threading, http.server
    def door(number, to, port, closes=False):
        print("closes" if closes else "opens", number, to, port, flush=True)
        if closes: subprocess.run("nft flush chain ip home doors", shell=True)
        else: subprocess.run(f'nft add rule ip home doors iifname "out" udp dport {number} dnat to {to}:{port}', shell=True)
    if kind == "natpmp":
        way = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); way.bind(("192.168.1.1", 5351))
        while True:
            letter, who = way.recvfrom(100)
            if letter[0] != 0: way.sendto(struct.pack(">BBHI", 0, 128 + letter[1], 1, 0), who)
            elif letter[1] == 0: way.sendto(struct.pack(">BBHI", 0, 128, 0, 1) + socket.inet_aton(address), who)
            else:
                inside, outside, lasts = struct.unpack(">HHI", letter[4:12])
                door(outside or inside, who[0], inside, lasts == 0)
                way.sendto(struct.pack(">BBHIHHI", 0, 129, 0, 1, inside, outside, lasts), who)
    TYPE = "urn:schemas-upnp-org:service:WANIPConnection:1"
    class Page(http.server.BaseHTTPRequestHandler):
        def say(self, text): self.send_response(200); self.send_header("Content-Length", str(len(text))); self.end_headers(); self.wfile.write(text.encode())
        def do_GET(self): self.say(f'<?xml version="1.0"?><root xmlns="urn:schemas-upnp-org:device-1-0"><device><deviceList><device><serviceList><service><serviceType>{TYPE}</serviceType><controlURL>/control</controlURL></service></serviceList></device></deviceList></device></root>')
        def do_POST(self):
            text = self.rfile.read(int(self.headers["Content-Length"])).decode()
            tag = lambda name: (re.search(f"<{name}>([^<]*)</{name}>", text) or [0, ""])[1]
            if "GetExternalIPAddress" in text: self.say(f"<e><NewExternalIPAddress>{address}</NewExternalIPAddress></e>"); return
            door(tag("NewExternalPort"), tag("NewInternalClient"), tag("NewInternalPort"), "DeletePortMapping" in text)
            self.say("<e/>")
        def log_message(self, *_): pass
    threading.Thread(target=http.server.HTTPServer(("192.168.1.1", 5000), Page).serve_forever, daemon=True).start()
    way = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); way.bind(("", 1900))
    way.setsockopt(socket.IPPROTO_IP, socket.IP_ADD_MEMBERSHIP, socket.inet_aton("239.255.255.250") + socket.inet_aton("192.168.1.1"))
    while True:
        letter, who = way.recvfrom(1000)
        if b"M-SEARCH" in letter: way.sendto(b"HTTP/1.1 200 OK\r\nLOCATION: http://192.168.1.1:5000/root.xml\r\nST: urn:schemas-upnp-org:device:InternetGatewayDevice:1\r\n\r\n", who)

if __name__ == "__main__":
    match sys.argv[1:]:
        case ["router", kind, address]: router(kind, address)
        case ["mix"]: mix()
        case ["check", kind]: print(check(kind))
        case ["meet", one, other]: print(meet(one, other, 1))
        case ["meet"]:
            pairs = list(itertools.product(KINDS, KINDS))
            with ThreadPoolExecutor(int(os.environ.get("AT_ONCE", 4))) as pool: found = dict(zip(pairs, pool.map(lambda p: meet(*p[1], p[0], False), enumerate(pairs))))
            print("| host \\ friend | " + " | ".join(KINDS) + " |\n|" + " --- |" * (len(KINDS) + 1))
            for one in KINDS: print(f"| {one} | " + " | ".join(found[one, other] for other in KINDS) + " |", flush=True)
        case _: print(__doc__)
