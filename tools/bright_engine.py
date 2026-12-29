#!/usr/bin/env python3
"""Makes a copy of Godot 4.8 for Linux that believes that its screen can go above white. There is no HDR on a computer without such a screen, but
with this copy and --hdr the engine works out the same picture, and tools/light.py can say what is brighter than white: docs/light.md.
    tools/bright_engine.py GODOT COPY 4          4 times as bright as the white of the panels
The installed Godot stays as it is. Only for the program of Godot 4.8 stable with .NET, x86_64: in another one the places are elsewhere, and it stops."""
import os
import struct
import sys
from pathlib import Path

ASKED, WORKED_OUT, SKIPPED = 0x44e93d0, 0x45afdc0, 0x462007c # Window.get_output_max_linear_value, the same for the drawing, and "only if the screen is one"

source, copy, room = Path(sys.argv[1]).resolve(), Path(sys.argv[2]), float(sys.argv[3])
program = bytearray(source.read_bytes())


def place(address):
    first, count = struct.unpack_from('<Q', program, 32)[0], struct.unpack_from('<H', program, 56)[0]
    for n in range(count):
        kind, _, offset, start, _, size, _, _ = struct.unpack_from('<IIQQQQQQ', program, first + n * 56)
        if kind == 1 and start <= address < start + size:
            return address - start + offset
    sys.exit('This is not the Godot that the places are for.')


answer = b'\xb8' + struct.pack('<f', room) + b'\x66\x0f\x6e\xc0\xc3' # mov eax, room; movd xmm0, eax; ret
for address, before, after in ((ASKED, 'f30f1005', answer), (WORKED_OUT, '534889fb', answer), (SKIPPED, '0f8480faffff', b'\x90' * 6)):
    at = place(address)
    if program[at:at + len(before) // 2].hex() != before:
        sys.exit('This is not the Godot that the places are for.')
    program[at:at + len(after)] = after
copy.parent.mkdir(parents=True, exist_ok=True)
copy.write_bytes(program)
copy.chmod(0o755)
beside = copy.parent / 'GodotSharp'
if not beside.exists():
    os.symlink(source.parent / 'GodotSharp', beside)
print(f'{copy}: a screen with {room:g} times white')
