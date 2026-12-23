"""Export the project's small SVG primitive subset to PNG, using only Python's standard library.
Supported: rect (including rx), circle and straight M/L/H/V paths, solid fill/stroke.
SVG remains the editable source; PNG avoids adding a Unity SVG runtime dependency.
"""
import math
import re
import struct
import zlib
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]


def color(value):
    if value in (None, 'none'):
        return None
    return tuple(int(value[i:i + 2], 16) for i in (1, 3, 5))


def segments(path):
    tokens = re.findall(r'[MLHV]|-?\d+(?:\.\d+)?', path)
    output, previous, command, i = [], None, None, 0
    while i < len(tokens):
        if tokens[i] in 'MLHV':
            command = tokens[i]
            i += 1
        x, y = previous or (0, 0)
        if command in ('M', 'L'):
            point = float(tokens[i]), float(tokens[i + 1])
            i += 2
        else:
            point = (float(tokens[i]), y) if command == 'H' else (x, float(tokens[i]))
            i += 1
        if previous is not None and command != 'M':
            output.append((previous, point))
        previous = point
        if command == 'M':
            command = 'L'
    return output


def distance(x, y, a, b):
    dx, dy = b[0] - a[0], b[1] - a[1]
    t = max(0, min(1, ((x - a[0]) * dx + (y - a[1]) * dy) / (dx * dx + dy * dy or 1)))
    return math.hypot(x - a[0] - t * dx, y - a[1] - t * dy)


def export(source):
    svg = ET.parse(source).getroot()
    width, height = int(svg.attrib['width']), int(svg.attrib['height'])
    shapes = []
    for node in svg:
        a = node.attrib
        tag = node.tag.split('}')[-1]
        if tag not in ('circle', 'rect', 'path'):
            raise ValueError(f'Unsupported SVG shape: {tag}')
        shapes.append((tag, a, color(a.get('fill')), color(a.get('stroke')),
                       float(a.get('stroke-width', 0)), segments(a['d']) if tag == 'path' else []))
    raw = bytearray()
    for py in range(height):
        raw.append(0)
        for px in range(width):
            sums = [0, 0, 0, 0]
            for oy, ox in ((.25, .25), (.25, .75), (.75, .25), (.75, .75)):
                x, y = px + ox, py + oy
                rgba = None
                for tag, a, fill, stroke, sw, lines in shapes:
                    if tag == 'circle':
                        d = math.hypot(x - float(a['cx']), y - float(a['cy'])) - float(a['r'])
                    elif tag == 'rect':
                        w, h = float(a['width']), float(a['height'])
                        r = float(a.get('rx', 0))
                        qx = abs(x - float(a['x']) - w / 2) - w / 2 + r
                        qy = abs(y - float(a['y']) - h / 2) - h / 2 + r
                        d = math.hypot(max(qx, 0), max(qy, 0)) + min(max(qx, qy), 0) - r
                    else:
                        d = min(distance(x, y, start, end) for start, end in lines)
                    if tag != 'path' and d <= 0 and fill:
                        rgba = fill
                    if stroke and abs(d) <= sw / 2:
                        rgba = stroke
                if rgba:
                    for i in range(3):
                        sums[i] += rgba[i]
                    sums[3] += 255
            alpha = sums[3] // 4
            raw.extend([round(v * 255 / sums[3]) if sums[3] else 0 for v in sums[:3]] + [alpha])
    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    png = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', struct.pack('>IIBBBBB', width, height, 8, 6, 0, 0, 0))
    png += chunk(b'IDAT', zlib.compress(raw)) + chunk(b'IEND', b'')
    target = ROOT / 'Assets/Resources/UI' / (source.stem + '.png')
    target.write_bytes(png)
    print(target.relative_to(ROOT))


if __name__ == '__main__':
    for source in sorted((ROOT / 'Art/UI').glob('*.svg')):
        export(source)
