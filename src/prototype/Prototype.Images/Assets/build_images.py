"""Draws the images of the showcase, using nothing but the standard library."""

import math
import random
import struct
import zlib
from pathlib import Path

from prepare_textures import pack_bc7, pack_rgba8

TARGET = Path(__file__).resolve().parent
CLEAR = (0, 0, 0, 0)
INK = (0x2B, 0x21, 0x38, 255)

# One letter for each color of the traveler.
CLOTHES = {
    ".": CLEAR,
    "k": INK,
    "h": (0xD0, 0x5C, 0x44, 255),
    "H": (0x98, 0x3B, 0x34, 255),
    "s": (0xF2, 0xC4, 0x96, 255),
    "c": (0x45, 0x8C, 0x99, 255),
    "C": (0x2E, 0x60, 0x72, 255),
    "b": (0xE0, 0xAE, 0x4C, 255),
    "p": (0x6B, 0x5A, 0x7E, 255),
    "q": (0x4C, 0x40, 0x5E, 255),
    "o": (0x6A, 0x48, 0x34, 255),
}

BODY = [
    "......kkkk......",
    "....kkhhhhkk....",
    "...khhhhhhhhk...",
    "..khhhhhhhhhhk..",
    "..khhhhssssshk..",
    "..khhhsssssssk..",
    "..khHhsksssksk..",
    "..khHhsksssksk..",
    "..kHHhsssssssk..",
    "...kHHhsssssk...",
    "...kkHHhhhhk....",
    "..kccHHHHcck....",
    ".kcccccccccck...",
    ".kccCcccccCck...",
    ".kccCcccccCck...",
    ".kskkbbbbbksk...",
    "..kkccccCCkk....",
    "...kccccCCk.....",
]

STAND = [
    "...kppkkqqk.....",
    "...kppkkqqk.....",
    "...kppkkqqk.....",
    "...kookkook.....",
    "...koookkoook...",
    "...kkkkk.kkkkk..",
]

APART = [
    "...kqqqpppk.....",
    "..kqqqkkpppk....",
    ".kqqk...kppk....",
    "kook.....kook...",
    "koook....koook..",
    ".kkkk....kkkkk..",
]

TOGETHER = [
    "...kpppqqk......",
    "...kppkqqk......",
    "...kppkkqqk.....",
    "...kookkoook....",
    "...koookkkk.....",
    "...kkkkk........",
]


class Image:
    """Colors of an image, row by row from the top."""

    def __init__(self, width, height, color=CLEAR):
        self.width, self.height = width, height
        self.pixels = [color] * (width * height)

    def put(self, x, y, color):
        if 0 <= x < self.width and 0 <= y < self.height:
            self.pixels[y * self.width + x] = color

    def get(self, x, y):
        return self.pixels[y * self.width + x] if 0 <= x < self.width and 0 <= y < self.height else CLEAR

    def fill(self, x, y, width, height, color):
        for row in range(y, y + height):
            for column in range(x, x + width):
                self.put(column, row, color)

    def paste(self, other, x, y):
        for row in range(other.height):
            for column in range(other.width):
                self.put(x + column, y + row, other.get(column, row))

    def save(self, name):
        """Writes a PNG with transparency."""

        def chunk(kind, data):
            return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

        rows = bytearray()
        for row in range(self.height):
            rows.append(0)
            for pixel in self.pixels[row * self.width : (row + 1) * self.width]:
                rows += bytes(pixel)
        header = struct.pack(">IIBBBBB", self.width, self.height, 8, 6, 0, 0, 0)
        (TARGET / f"{name}.png").write_bytes(
            b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", header)
            + chunk(b"IDAT", zlib.compress(bytes(rows), 9))
            + chunk(b"IEND", b"")
        )

    def prepare(self, name):
        """Writes the same image as the GPU reads it, without compression and in BC7."""
        for extension, pack in (("rgba8", pack_rgba8), ("bc7", pack_bc7)):
            (TARGET / f"Prepared/{name}.{extension}").write_bytes(pack(self.width, self.height, self.pixels))


def shade(color, amount):
    return (*(min(255, round(part * amount)) for part in color[:3]), 255)


def draw_traveler(legs, swaps=False, drop=0, blinks=False):
    """One frame of 16 by 24, whose feet always touch the last row."""
    frame = Image(16, 24)
    for row, line in enumerate(legs):
        for column, letter in enumerate(line):
            # The far leg is darker, and the legs change places in the second half of a step.
            letter = {"p": "q", "q": "p"}.get(letter, letter) if swaps else letter
            frame.put(column, 18 + row, CLOTHES[letter])
    for row, line in enumerate(BODY):
        for column, letter in enumerate(line):
            is_eye = row in (6, 7) and column in (7, 11)
            if letter != ".":
                frame.put(
                    column,
                    row + drop,
                    CLOTHES["s" if is_eye and blinks and row == 6 else letter],
                )
    return frame


def build_traveler():
    """Four frames of a walk, and then two of someone who stands: with the eyes open and closed."""
    sheet = Image(64, 48)
    frames = [
        draw_traveler(APART, drop=1),
        draw_traveler(TOGETHER),
        draw_traveler(APART, swaps=True, drop=1),
        draw_traveler(TOGETHER, swaps=True),
        draw_traveler(STAND),
        draw_traveler(STAND, blinks=True),
    ]
    for index, frame in enumerate(frames):
        sheet.paste(frame, index % 4 * 16, index // 4 * 24)
    sheet.save("traveler")


def build_chest():
    """Five frames of 24 by 24 of a chest that opens."""
    wood, metal = (0x94, 0x5F, 0x3A, 255), (0xD8, 0xA8, 0x4A, 255)
    sheet = Image(120, 24)
    for index, (lid, gap) in enumerate([(7, 0), (7, 2), (5, 4), (3, 6), (3, 6)]):
        frame = Image(24, 24)
        frame.fill(2, 13, 20, 11, INK)
        frame.fill(3, 14, 18, 9, wood)
        for row in (16, 19):
            frame.fill(3, row, 18, 1, shade(wood, 0.8))
        for column in (3, 19):
            frame.fill(column, 14, 2, 9, metal)
        top = 13 - gap - lid
        if gap:
            inside = (0xFF, 0xE2, 0x8A, 255) if index == 4 else (0x4A, 0x2C, 0x28, 255)
            frame.fill(3, 13 - gap, 18, gap + 1, INK)
            frame.fill(4, 14 - gap, 16, gap, inside)
        frame.fill(3, top, 18, 1, INK)
        frame.fill(2, top + 1, 20, lid, INK)
        frame.fill(3, top + 1, 18, lid - 1, shade(wood, 1.15))
        for column in (3, 19):
            frame.fill(column, top + 1, 2, lid - 1, metal)
        frame.fill(11, 13 - gap - 2, 2, 3, metal)
        sheet.paste(frame, index * 24, 0)
    sheet.save("chest")


def add_outline(image):
    """Surrounds what is drawn with a dark line."""
    edges = [
        (x, y)
        for y in range(image.height)
        for x in range(image.width)
        if not image.get(x, y)[3] and any(image.get(x + dx, y + dy)[3] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
    ]
    for x, y in edges:
        image.put(x, y, INK)


def draw_leaves(image, dice, x, y, radius, color):
    """A ball of leaves, with a border that is not even and some holes."""
    for row in range(-radius - 1, radius + 2):
        for column in range(-radius - 1, radius + 2):
            distance = math.hypot(column, row) + dice.uniform(-0.9, 0.9)
            if distance > radius or dice.random() < 0.025:
                continue
            light = 1.15 - 0.35 * (column * 0.4 + row) / radius + dice.choice((-0.12, 0, 0, 0.12))
            image.put(x + column, y + row, shade(color, max(0.55, round(light * 6) / 6)))


def build_plants():
    """A tree, a bush, and flowers, of 32 by 32 each."""
    dice = random.Random(13)
    sheet = Image(96, 32)
    trunk = (0x7A, 0x52, 0x3C, 255)

    tree = Image(32, 32)
    tree.fill(14, 19, 4, 13, trunk)
    tree.fill(17, 19, 1, 13, shade(trunk, 0.7))
    tree.fill(12, 31, 8, 1, trunk)
    for x, y, radius in ((10, 14, 7), (22, 14, 7), (16, 9, 8)):
        draw_leaves(tree, dice, x, y, radius, (0x5A, 0xA0, 0x58, 255))

    bush = Image(32, 32)
    for x, y, radius in ((9, 25, 6), (22, 25, 6), (16, 21, 7)):
        draw_leaves(bush, dice, x, y, radius, (0x4C, 0x8E, 0x6A, 255))
    bush.fill(8, 31, 16, 1, (0x35, 0x66, 0x50, 255))

    flowers = Image(32, 32)
    for x, height, color in (
        (6, 11, 0xE8708A),
        (12, 16, 0xF2D16B),
        (19, 13, 0xE8708A),
        (25, 17, 0x9C8CF0),
    ):
        for row in range(height):
            flowers.put(x + (row // 5) % 2, 31 - row, (0x5A, 0xA0, 0x58, 255))
        flowers.fill(x - 2, 29, 2, 1, (0x5A, 0xA0, 0x58, 255))
        petals = (color >> 16, color >> 8 & 255, color & 255, 255)
        for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
            flowers.fill(x + dx * 2 - 1, 30 - height + dy * 2 - 1, 2, 2, petals)
        flowers.fill(x - 1, 29 - height, 2, 2, (0xFF, 0xF2, 0xC0, 255))

    for index, plant in enumerate((tree, bush, flowers)):
        if index < 2:
            add_outline(plant)
        sheet.paste(plant, index * 32, 0)
    sheet.save("plants")
    sheet.prepare("plants")


def build_sign():
    """A board with an arrow, of 32 by 20."""
    wood = (0xB0, 0x7C, 0x4C, 255)
    sign = Image(32, 20)
    sign.fill(0, 1, 32, 18, INK)
    sign.fill(1, 0, 30, 20, INK)
    sign.fill(1, 1, 30, 18, wood)
    for row in (6, 12):
        sign.fill(1, row, 30, 1, shade(wood, 0.8))
    paint = (0xFF, 0xF0, 0xCC, 255)
    sign.fill(6, 8, 14, 4, paint)
    for step in range(6):
        sign.fill(20 + step, 4 + step, 1, 12 - 2 * step, paint)
    sign.save("sign")


def build_smooth(name, size, get_pixel):
    """An image without steps. The function gets a point from -1 to 1 and returns a color and how much it covers."""
    image = Image(size, size)
    for row in range(size):
        for column in range(size):
            (red, green, blue), alpha = get_pixel((column + 0.5) / size * 2 - 1, (row + 0.5) / size * 2 - 1, 2 / size)
            image.put(column, row, (red, green, blue, round(255 * min(max(alpha, 0), 1))))
    image.save(name)
    return image


def get_fern(x, y, pixel):
    """A stem with leaves on both sides, and a border of one pixel."""
    covered = min(0.018 - abs(x), y + 0.86, 1 - y) / pixel + 0.5
    for index in range(9):
        base = 0.86 - index * 0.19
        length = 0.86 * math.sin((index + 1.6) / 10.6 * math.pi) ** 0.8
        # Along the leaf, which goes up and to the side, and across it.
        along = (abs(x) * 0.86 - (y - base) * 0.5) / length
        across = abs(abs(x) * 0.5 + (y - base) * 0.86)
        if 0 < along < 1:
            covered = max(covered, (0.075 * math.sin(math.pi * along**0.7) - across) / pixel + 0.5)
    light = 0.75 + 0.35 * abs(x)
    return (round(0x58 * light), round(0xB8 * light), round(0x6A * light)), covered


def get_circle(x, y, pixel):
    """The lines of a compass, to lie on the ground."""
    distance = math.hypot(x, y)
    angle = math.atan2(y, x)
    covered = max(0.03 - abs(distance - radius) for radius in (0.9, 0.66))
    for index in range(8):
        turn = angle - index * math.pi / 4
        along, across = distance * math.cos(turn), abs(distance * math.sin(turn))
        length = 0.62 if index % 2 == 0 else 0.4
        if 0 < along < length:
            covered = max(covered, 0.11 * (1 - along / length) - across)
    return (0xF4, 0xE2, 0xB0), covered / pixel + 0.5


def get_glow(x, y, _):
    """A light that is weaker away from the center."""
    return (255, 255, 255), max(0, 1 - math.hypot(x, y)) ** 2


def build_parts():
    """Parts of several sizes, with a color around them that nobody should see."""
    image = Image(16, 8, (0xFF, 0x00, 0xFF, 255))
    image.put(1, 1, (0xFF, 0xFF, 0xFF, 255))
    for index, green in enumerate((0x40, 0x70, 0xA0, 0xD0)):
        image.put(4 + index % 2, 1 + index // 2, (0x30, green, 0xE0, 255))
    for index in range(12):
        image.put(9 + index % 4, 1 + index // 4, (0x20 + 0x10 * index, 0xC0, 0x40, 255))
    image.save("parts")


def add_part(sheet, part, x, y):
    """Puts a part in an image with others, and repeats its edge around it, where a filter also reads."""
    for row in range(-1, part.height + 1):
        for column in range(-1, part.width + 1):
            inside = (
                min(max(column, 0), part.width - 1),
                min(max(row, 0), part.height - 1),
            )
            sheet.put(x + column, y + row, part.get(*inside))


def draw_planks(width, height, color):
    """Boards of six rows, each one with its own tone."""
    wall = Image(width, height)
    for row in range(height):
        tone = (1, 0.93, 1.05, 0.97)[row // 6 % 4] * (0.72 if row % 6 == 5 else 1)
        wall.fill(0, row, width, 1, shade(color, tone))
    return wall


def draw_window(wall, x, y):
    wall.fill(x, y, 10, 9, INK)
    wall.fill(x + 1, y + 1, 8, 7, (0x8F, 0xC7, 0xD9, 255))
    wall.fill(x + 1, y + 1, 3, 2, (0xD6, 0xEF, 0xF2, 255))
    wall.fill(x + 4, y + 1, 1, 7, INK)
    wall.fill(x - 1, y + 9, 12, 1, (0xE9, 0xDF, 0xC8, 255))


def build_house():
    """The parts of a house in one image. Pink is what no part has, so that a wrong coordinate is easy to see."""
    paint, wood = (0xD9, 0xB9, 0x8C, 255), (0x8A, 0x5A, 0x3C, 255)
    sheet = Image(128, 64, (0xFF, 0x00, 0xFF, 255))

    front = draw_planks(36, 24, paint)
    front.fill(6, 6, 10, 18, INK)
    front.fill(7, 7, 8, 17, wood)
    front.fill(8, 9, 6, 6, shade(wood, 0.8))
    front.put(13, 17, (0xF2, 0xD1, 0x6B, 255))
    draw_window(front, 22, 8)

    side = draw_planks(36, 24, paint)
    draw_window(side, 4, 8)
    draw_window(side, 22, 8)

    roof = Image(42, 27)
    for row in range(roof.height):
        for column in range(roof.width):
            place = column + 3 * (row // 5 % 2)
            tone = 0.68 if row % 5 == 4 else 0.82 if place % 6 == 5 else 1 + 0.06 * (place // 6 % 3 - 1)
            roof.put(column, row, shade((0xB8, 0x4E, 0x42, 255), tone))

    edge = Image(42, 3)
    edge.fill(0, 0, 42, 3, wood)
    edge.fill(0, 2, 42, 1, shade(wood, 0.7))
    for part, x, y in (
        (front, 1, 1),
        (side, 39, 1),
        (draw_planks(36, 17, paint), 77, 1),
        (roof, 1, 27),
        (edge, 45, 27),
    ):
        add_part(sheet, part, x, y)
    sheet.save("Models/house")


def build_tiles():
    """Stones of two sizes, whose right and left edges meet, and the top and bottom ones too."""
    image = Image(16, 16, (0x6E, 0x68, 0x72, 255))
    stones = ((0, 0, 9, 7), (10, 0, 5, 7), (0, 8, 5, 7), (6, 8, 9, 7))
    for index, (x, y, width, height) in enumerate(stones):
        color = shade((0xA8, 0xA2, 0x9C, 255), (1, 0.9, 0.94, 1.05)[index])
        image.fill(x, y, width, height, color)
        image.fill(x, y, width, 1, shade(color, 1.12))
    image.save("tiles")


def build_fence():
    """Two posts with holes around them. It repeats to the sides, and has a margin only at the top and at the bottom."""
    paint = (0xEF, 0xE8, 0xDA, 255)
    part = Image(16, 14)
    for row in (4, 10):
        part.fill(0, row, 16, 2, shade(paint, 0.82))
    for x in (1, 9):
        part.fill(x, 1, 5, 13, paint)
        part.fill(x + 1, 0, 3, 1, paint)
        part.fill(x + 4, 1, 1, 13, shade(paint, 0.7))
    image = Image(16, 16)
    add_part(image, part, 0, 1)
    image.save("Models/fence")
    image.prepare("fence")


if __name__ == "__main__":
    build_traveler()
    build_chest()
    build_plants()
    build_sign()
    build_smooth("fern", 256, get_fern).prepare("fern")
    build_smooth("circle", 256, get_circle)
    build_smooth("glow", 64, get_glow)
    build_parts()
    build_house()
    build_tiles()
    build_fence()
