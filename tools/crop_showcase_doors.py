#!/usr/bin/env python3
"""Build assets/ShowcaseDoors.png from the uploaded furniture spritesheet.

Source sheet: 208x432. Row y=0..47 holds six door designs. Each door is a
32x48 cell (2x3 tiles) at x = 0, 32, 64, 96, 128, 160. The artwork inside a
cell is ~36px tall, so a 32x32 crop cuts the bottom of every door off.

Output atlas: 64x48 = two 32x48 slots side by side.
  slot 0 at x=0  -> Entrance door -> SpriteIndex 0
  slot 1 at x=32 -> Return door   -> SpriteIndex 2
(Furniture SpriteIndex counts 16px steps and wraps at the atlas width: 64px.)
"""
import re
import sys
from pathlib import Path
from PIL import Image

SOURCE = Path("assets/TileSheets_furniture_3_.png/TileSheets_furniture_3_.png")
OUTPUT = Path("assets/ShowcaseDoors.png")
MOD_ENTRY = Path("ModEntry.cs")

SHEET_SIZE = (208, 432)
DOOR_W, DOOR_H = 32, 48          # 2x3 tiles
ATLAS_W = 64

# Door design number (1-6, left to right in the top row) used for each Showcase door.
ENTRANCE_DESIGN = 1
RETURN_DESIGN = 4

def fail(msg):
    print("ERROR: " + msg, file=sys.stderr)
    sys.exit(1)

def source_rect(design):
    x = (design - 1) * DOOR_W
    return (x, 0, x + DOOR_W, DOOR_H)

def check_isolated_door(sheet, rect, label):
    """Prove the rectangle holds one whole door: art does not touch the crop edge,
    and the pixel columns just outside the crop are empty."""
    x0, y0, x1, y1 = rect
    cell = sheet.crop(rect)
    bbox = cell.getchannel("A").getbbox()
    if bbox is None:
        fail(f"{label}: crop is empty")
    l, t, r, b = bbox  # r, b exclusive
    if l <= 0 or t <= 0 or r >= DOOR_W or b >= DOOR_H:
        fail(f"{label}: artwork bbox {bbox} touches the crop edge, door would be cut off")
    for x in (x0 - 1, x1):
        if 0 <= x < sheet.width:
            col = sheet.crop((x, y0, x + 1, y1)).getchannel("A").getbbox()
            if col is not None:
                fail(f"{label}: opaque pixels in column x={x} just outside the crop")
    print(f"{label}: source rect {rect}, artwork bbox inside cell {bbox} "
          f"({r-l}x{b-t} px), clear of crop edges")
    return cell

def main():
    if not SOURCE.is_file():
        fail(f"missing source sheet {SOURCE}")
    sheet = Image.open(SOURCE).convert("RGBA")
    if sheet.size != SHEET_SIZE:
        fail(f"source sheet is {sheet.size}, expected {SHEET_SIZE}")

    entrance = check_isolated_door(sheet, source_rect(ENTRANCE_DESIGN), "entrance")
    ret = check_isolated_door(sheet, source_rect(RETURN_DESIGN), "return")
    if entrance.tobytes() == ret.tobytes():
        fail("entrance and return crops are identical")

    atlas = Image.new("RGBA", (ATLAS_W, DOOR_H), (0, 0, 0, 0))
    atlas.paste(entrance, (0, 0))        # paste without mask: exact pixel copy, no blending
    atlas.paste(ret, (DOOR_W, 0))
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(OUTPUT)

    # Re-open the written file and compare against the source sheet itself.
    out = Image.open(OUTPUT)
    if out.mode != "RGBA" or out.size != (ATLAS_W, DOOR_H):
        fail(f"written atlas is {out.mode} {out.size}")
    out = out.convert("RGBA")

    # ModEntry.cs must agree with the atlas: parse the real furniture strings.
    text = MOD_ENTRY.read_text(encoding="utf-8")
    expected = {"EntranceDoorId": (ENTRANCE_DESIGN, 0), "ReturnDoorId": (RETURN_DESIGN, DOOR_W)}
    for key, (design, atlas_x) in expected.items():
        m = re.search(r'furniture\[' + key + r'\]=' + key + r'\+"([^"]*)"', text)
        if not m:
            fail(f"could not find furniture entry for {key} in ModEntry.cs")
        f = m.group(1).strip("/").split("/")
        # fields after the ID: type, source size, bbox size, rotations, price, placement, name, spriteIndex
        src_size, sprite_index = f[1], int(f[7])
        if src_size != f"{DOOR_W//16} {DOOR_H//16}":
            fail(f"{key}: ModEntry source size '{src_size}' != '{DOOR_W//16} {DOOR_H//16}'")
        # Game rule: rect = (index*16 % textureWidth, index*16 // textureWidth * 16, w, h)
        gx = sprite_index * 16 % ATLAS_W
        gy = sprite_index * 16 // ATLAS_W * 16
        game_rect = (gx, gy, gx + DOOR_W, gy + DOOR_H)
        if game_rect[0] != atlas_x or game_rect[1] != 0:
            fail(f"{key}: SpriteIndex {sprite_index} resolves to {game_rect[:2]}, atlas slot is ({atlas_x}, 0)")
        got = out.crop(game_rect).tobytes()
        want = sheet.crop(source_rect(design)).tobytes()
        if got != want:
            fail(f"{key}: atlas pixels at SpriteIndex {sprite_index} differ from source design {design}")
        print(f"{key}: SpriteIndex {sprite_index} -> atlas rect {game_rect} == source design #{design} "
              f"rect {source_rect(design)} (byte-identical, size '{src_size}')")
    print(f"Wrote {OUTPUT} ({ATLAS_W}x{DOOR_H}, RGBA)")

if __name__ == "__main__":
    main()
