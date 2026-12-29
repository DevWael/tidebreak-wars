#!/usr/bin/env python3
"""Moves the note of .NET to the end of the list of files in a program for Windows or Linux. tools/release.sh calls it.

  tools/note_last.py PROGRAM

At its first start the program unpacks .NET into a folder of the player, in the order of this list. One file, .dotnet-publish-manifest, says
which version lies there, and when it is right nothing is unpacked again. Godot puts it first. So when the first start was broken off (the
disk was full, somebody was impatient), the note was there and the libraries were not, and the game never started again. Now it comes last.
Only the list changes: every file stays at its place. The game for a Mac unpacks nothing.
"""
import mmap, struct, sys

NOTE = b"/.dotnet-publish-manifest"


def main(path):
    with open(path, "r+b") as file, mmap.mmap(file.fileno(), 0) as pack:
        start = 0
        if pack[:4] != b"GDPC":
            if pack[-4:] != b"GDPC": sys.exit(f"{path} has no game in it")
            start = len(pack) - 12 - struct.unpack("<Q", pack[-12:-4])[0]
        if struct.unpack("<I", pack[start + 4:start + 8])[0] < 3: sys.exit("This form of a package is not known")
        at = start + struct.unpack("<Q", pack[start + 32:start + 40])[0]
        count, = struct.unpack("<I", pack[at:at + 4])
        first = at = at + 4
        rows, notes = [], []
        for _ in range(count):
            length, = struct.unpack("<I", pack[at:at + 4])
            row = pack[at:at + 4 + length + 36]
            (notes if row[4:4 + length].rstrip(b"\0").endswith(NOTE) else rows).append(row)
            at += len(row)
        if len(notes) != 1: sys.exit(f"{path} has {len(notes)} notes of .NET, and one was expected")
        pack[first:at] = b"".join(rows + notes)
    print(f"{path}: the note of .NET is the last of {count} files")


if __name__ == "__main__":
    if len(sys.argv) != 2: sys.exit(__doc__)
    main(sys.argv[1])
