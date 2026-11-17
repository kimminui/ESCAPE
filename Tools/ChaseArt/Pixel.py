"""Small RGBA canvas for editing the chase pack at native pixel size."""
import math
import struct
import zlib
from functools import lru_cache


@lru_cache(maxsize=256)
def _hex(value):
    value = value.lstrip("#")
    if len(value) not in (6, 8):
        raise ValueError(f"Expected RRGGBB or RRGGBBAA: {value}")
    return tuple(bytes.fromhex(value))


def rgb(value):
    channels = _hex(value) if isinstance(value, str) else tuple(value)
    return (*channels, 255) if len(channels) == 3 else channels


def _chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))


class Image:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.data = bytearray(w * h * 4)

    def _over(self, i, rgba):
        r, g, b, a = rgba
        if a == 255:
            self.data[i:i+4] = bytes(rgba)
        elif a:
            dr, dg, db, da = self.data[i:i+4]
            total = a * 255 + da * (255 - a)
            self.data[i:i+4] = bytes(
                [(x * a * 255 + y * da * (255 - a) + total // 2) // total
                 for x, y in ((r, dr), (g, dg), (b, db))] + [(total + 127) // 255]
            )

    def pixel(self, x, y, color):
        x, y = round(x), round(y)
        if 0 <= x < self.w and 0 <= y < self.h:
            self._over(4 * (y * self.w + x), rgb(color))

    def rect(self, x, y, w, h, color):
        x, y, w, h = map(round, (x, y, w, h))
        left, right = max(x, 0), min(x + w, self.w)
        if left >= right:
            return
        c = rgb(color)
        if not c[3]:
            return
        row = bytes(c) * (right - left) if c[3] == 255 else None
        for iy in range(max(y, 0), min(y + h, self.h)):
            start = 4 * (iy * self.w + left)
            if row is not None:
                self.data[start:start+len(row)] = row
            else:
                for i in range(start, start + (right-left)*4, 4):
                    self._over(i, c)

    def line(self, x0, y0, x1, y1, color, width=1):
        x0, y0, x1, y1 = map(round, (x0, y0, x1, y1))
        dx, dy = abs(x1 - x0), -abs(y1 - y0)
        sx, sy = (1 if x0 < x1 else -1), (1 if y0 < y1 else -1)
        err = dx + dy
        while True:
            self.rect(x0 - width // 2, y0 - width // 2, width, width, color)
            if x0 == x1 and y0 == y1:
                break
            twice = 2 * err
            if twice >= dy:
                err += dy
                x0 += sx
            if twice <= dx:
                err += dx
                y0 += sy

    def polygon(self, points, color):
        edges = list(zip(points, points[1:] + points[:1]))
        for y in range(max(0, math.floor(min(p[1] for p in points))),
                       min(self.h, math.ceil(max(p[1] for p in points)) + 1)):
            scan = y + 0.5
            xs = sorted(x0 + (scan - y0) * (x1 - x0) / (y1 - y0)
                        for (x0, y0), (x1, y1) in edges if min(y0, y1) <= scan < max(y0, y1))
            for left, right in zip(xs[::2], xs[1::2]):
                x0, x1 = math.ceil(left - 0.5), math.ceil(right - 0.5)
                self.rect(x0, y, x1 - x0, 1, color)

    def ellipse(self, x, y, w, h, color):
        if w <= 0 or h <= 0:
            return
        for dy in range(h):
            span = w * math.sqrt(max(0, 1 - ((dy + .5 - h/2) / (h/2))**2)) / 2
            left, right = math.ceil(w/2 - span - .5), math.ceil(w/2 + span - .5)
            self.rect(x + left, y + dy, right - left, 1, color)

    def blit(self, other, x=0, y=0):
        x, y = round(x), round(y)
        left, right = max(0, -x), min(other.w, self.w - x)
        if left >= right:
            return
        for sy in range(max(0, -y), min(other.h, self.h - y)):
            first = 4 * (sy * other.w + left)
            row = other.data[first:first + 4 * (right - left)]
            dest = 4 * ((sy + y) * self.w + left + x)
            if row[3::4].count(255) == right - left:
                self.data[dest:dest + len(row)] = row
            elif any(row[3::4]):
                for i in range(0, len(row), 4):
                    if row[i+3]:
                        self._over(dest+i, row[i:i+4])
        return self

    def crop(self, x, y, w, h):
        return Image(w, h).blit(self, -x, -y)

    def upscale(self, factor):
        out = Image(self.w * factor, self.h * factor)
        for y in range(self.h):
            row = self.data[y*self.w*4:(y+1)*self.w*4]
            expanded = b"".join(bytes(row[i:i+4]) * factor for i in range(0, len(row), 4))
            stride = len(expanded)
            out.data[y*factor*stride:(y+1)*factor*stride] = expanded * factor
        return out

    def png(self):
        rows = b"".join(b"\0" + self.data[i:i+self.w*4] for i in range(0, len(self.data), self.w*4))
        header = struct.pack(">IIBBBBB", self.w, self.h, 8, 6, 0, 0, 0)
        return b"\x89PNG\r\n\x1a\n" + _chunk(b"IHDR", header) + _chunk(b"IDAT", zlib.compress(rows, 9)) + _chunk(b"IEND", b"")

    def save(self, path):
        from pathlib import Path
        path = Path(path)
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(self.png())
