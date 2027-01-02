"""Prepares images for the GPU, as the tool of a game would, using nothing but the standard library.

It is an example. What it writes belongs to this showcase, and a real compressor gives better colors and is much faster.
"""

import struct
from functools import cache

MAGIC = b"PTX1"
RGBA8, BC7 = 0, 1

# How much of the second color each step has, of 64.
WEIGHTS_2 = (0, 21, 43, 64)
WEIGHTS_4 = (0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64)


@cache
def multiply(color, alpha):
    """Multiplies the linear color by the alpha, and encodes it in sRGB again. This is what the renderer expects."""
    value = color / 255
    linear = value / 12.92 if value <= 0.04045 else ((value + 0.055) / 1.055) ** 2.4
    linear *= alpha / 255
    return round((linear * 12.92 if linear <= 0.0031308 else 1.055 * linear ** (1 / 2.4) - 0.055) * 255)


def prepare(pixels):
    """Returns the pixels with their colors as the renderer expects them, whatever the format is."""
    return [(*(multiply(part, pixel[3]) for part in pixel[:3]), pixel[3]) for pixel in pixels]


def pack(width, height, kind, content):
    """A header with the size and the format, and the bytes as the GPU reads them."""
    return MAGIC + struct.pack("<III", width, height, kind) + content


def pack_rgba8(width, height, pixels):
    return pack(width, height, RGBA8, b"".join(map(bytes, prepare(pixels))))


def pack_bc7(width, height, pixels):
    if width % 4 or height % 4:
        raise ValueError("The sides of a texture in BC7 are multiples of 4.")
    colors = prepare(pixels)
    blocks = bytearray()
    for top in range(0, height, 4):
        for left in range(0, width, 4):
            rows = (colors[(top + row) * width + left :][:4] for row in range(4))
            blocks += compress(tuple(pixel for row in rows for pixel in row))
    return pack(width, height, BC7, bytes(blocks))


@cache
def compress(block):
    """Compresses 16 pixels. What is opaque stays opaque, and what is empty stays empty, so a mask keeps its shape."""
    alphas = {pixel[3] for pixel in block}
    return compress_apart(block) if alphas == {0, 255} else compress_together(block, alphas == {255})


def mix(first, second, weight):
    return ((64 - weight) * first + weight * second + 32) >> 6


def get_error(pixel, other):
    return sum((a - b) ** 2 for a, b in zip(pixel, other, strict=True))


def find_steps(block, steps):
    """Returns the closest step of each pixel, and how far all of them are."""
    chosen, total = [], 0
    for pixel in block:
        error, index = min((get_error(pixel, step), index) for index, step in enumerate(steps))
        chosen.append(index)
        total += error
    return chosen, total


def write(fields):
    """Puts numbers of several sizes one after the other, from the lowest bit."""
    value = place = 0
    for number, bits in fields:
        value |= number << place
        place += bits
    assert place == 128
    return value.to_bytes(16, "little")


def find_ends(block):
    """Returns the two ends of the line that goes through the middle of the pixels, along where they change the most."""
    middle = [sum(part) / 16 for part in zip(*block, strict=True)]
    moved = [[part - center for part, center in zip(pixel, middle, strict=True)] for pixel in block]
    axis = [1.0, 1.1, 0.9, 1.3]
    for _ in range(12):
        along = [sum(a * b for a, b in zip(pixel, axis, strict=True)) for pixel in moved]
        turned = [sum(amount * pixel[part] for amount, pixel in zip(along, moved, strict=True)) for part in range(4)]
        length = sum(part * part for part in turned) ** 0.5
        if length < 1e-9:
            return middle, middle
        axis = [part / length for part in turned]
    along = [sum(a * b for a, b in zip(pixel, axis, strict=True)) for pixel in moved]
    return tuple(
        [center + part * end for center, part in zip(middle, axis, strict=True)] for end in (min(along), max(along))
    )


def compress_together(block, is_opaque):
    """Mode 6: a line of 16 steps between two colors with their alphas, which share their last bit."""
    best = None
    ends = find_ends(block)
    for last in ((1, 1),) if is_opaque else ((0, 0), (0, 1), (1, 0), (1, 1)):
        values = [
            [min(max(round((part - bit) / 2), 0), 127) for part in end] for end, bit in zip(ends, last, strict=True)
        ]
        if is_opaque:
            values[0][3] = values[1][3] = 127
        first, second = ([part * 2 + bit for part in value] for value, bit in zip(values, last, strict=True))
        steps = [[mix(a, b, weight) for a, b in zip(first, second, strict=True)] for weight in WEIGHTS_4]
        chosen, error = find_steps(block, steps)
        if best is None or error < best[0]:
            best = error, values, last, chosen
    _, values, last, chosen = best
    if chosen[0] > 7:  # The first bit of the first pixel is not written, and has to be 0.
        values, last, chosen = (
            values[::-1],
            last[::-1],
            [15 - index for index in chosen],
        )
    return write(
        [(1 << 6, 7)]
        + [(value[part], 7) for part in range(4) for value in values]
        + [(bit, 1) for bit in last]
        + [(index, 4 if place else 3) for place, index in enumerate(chosen)]
    )


def compress_apart(block):
    """Mode 5: four steps of color, and the alpha apart from them. One end is black, which is what empty pixels have."""
    light = max(block, key=lambda pixel: sum(pixel[:3]))
    ends = [[0, 0, 0], [round(part * 127 / 255) for part in light[:3]]]
    first, second = ([part << 1 | part >> 6 for part in end] for end in ends)
    steps = [[mix(a, b, weight) for a, b in zip(first, second, strict=True)] for weight in WEIGHTS_2]
    chosen, _ = find_steps([pixel[:3] for pixel in block], steps)
    alphas, covered = [0, 255], [3 if pixel[3] else 0 for pixel in block]
    if chosen[0] > 1:
        ends, chosen = ends[::-1], [3 - index for index in chosen]
    if covered[0] > 1:
        alphas, covered = alphas[::-1], [3 - index for index in covered]
    return write(
        [(1 << 5, 6), (0, 2)]
        + [(end[part], 7) for part in range(3) for end in ends]
        + [(alpha, 8) for alpha in alphas]
        + [(index, 2 if place else 1) for indices in (chosen, covered) for place, index in enumerate(indices)]
    )
