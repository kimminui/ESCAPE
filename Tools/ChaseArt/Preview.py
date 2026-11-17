"""Representative 20:9 art boards; coordinates are native pixels from top-left."""
import json

from Pixel import Image

W, H, FLOOR = 800, 360, 270


def place(name, x, y, frame=0, *, anchor=False, flip=False):
    return dict(name=name, x=x, y=y, frame=frame, anchor=anchor, flip=flip)


def stages():
    for index, (title, bg) in enumerate((("Intake", "Intake"), ("Lift Shaft", "Shaft"), ("Filters", "Filters")), 1):
        items = []
        for layer in ("Far", "Mid", "Near"):
            for x, flip in ((-560, True), (80, False), (720, True)):
                items.append(place(bg + layer, x, 0, flip=flip))
        for row, y in enumerate(range(FLOOR, H, 32)):
            for col, x in enumerate(range(0, W, 32)):
                name = "GroundFill" if row else "GroundLeft" if col == 0 else "GroundRight" if x == W-32 else "GroundTop"
                items.append(place(name, x, y))
        if index == 1:
            items += [place("CheckpointActive", 147, FLOOR, anchor=True),
                      place("JumpCrate", 327, FLOOR-32),
                      place("SlideShutter", 511, FLOOR-64),
                      place("ExitOpen", 713, FLOOR, anchor=True)]
            coins = [(292,218),(316,197),(344,187),(372,197),(397,218),
                     (524,249),(551,249),(578,249)]
            pickups = [("SpeedShoe", 440, 246)]
        elif index == 2:
            items += [place("CheckpointInactive", 147, FLOOR, anchor=True),
                      place("JumpCrate", 284, FLOOR-32),
                      place("GroundFill", 316, FLOOR-32),
                      place("JumpStep", 316, FLOOR-64),
                      place("GroundFill", 348, FLOOR-32),
                      place("GroundFill", 348, FLOOR-64),
                      place("JumpStep", 348, FLOOR-96),
                      place("JumpStep", 380, FLOOR-96),
                      place("JumpStep", 412, FLOOR-96),
                      place("SlideShutter", 522, FLOOR-64),
                      place("ExitClosed", 728, FLOOR, anchor=True)]
            coins = [(303,207),(331,176),(362,143),(394,129),(427,138),(456,159),(484,189)]
            pickups = [("SpringShoe", 240, 246)]
        else:
            items += [place("JumpCrate", 256, FLOOR-32), place("SlideShutter", 448, FLOOR-64),
                      place("SlideShutter", 632, FLOOR-64), place("CheckpointActive", 143, FLOOR, anchor=True),
                      place("ExitOpen", 768, FLOOR, anchor=True)]
            for x in (328, 548):
                for n, segment in enumerate(("Left", "Middle", "Right")):
                    items.append(place("Sticky"+segment, x+n*32, FLOOR-32))
            coins = [(222,213),(249,194),(279,196),(309,217),(460,249),(486,249),(512,249),
                     (643,249),(668,249),(695,249)]
            pickups = [("SpeedShoe", 292, 246), ("SpringShoe", 599, 222)]
        items += [place("Coin", x, y) for x, y in coins]
        items += [place(name, x, y) for name, x, y in pickups]
        yield dict(title=title, items=items, number=index)


GLYPHS = {
    "0":(14,17,19,21,25,17,14), "1":(4,12,4,4,4,4,14), "2":(14,17,1,2,4,8,31),
    "3":(30,1,1,14,1,1,30), "4":(2,6,10,18,31,2,2), "5":(31,16,16,30,1,1,30),
    "6":(14,16,16,30,17,17,14), "7":(31,1,2,4,8,8,8), "8":(14,17,17,14,17,17,14),
    "9":(14,17,17,15,1,1,14),
    "A":(14,17,17,31,17,17,17), "B":(30,17,17,30,17,17,30), "C":(14,17,16,16,16,17,14),
    "D":(30,17,17,17,17,17,30), "E":(31,16,16,30,16,16,31), "F":(31,16,16,30,16,16,16),
    "G":(14,17,16,23,17,17,15), "H":(17,17,17,31,17,17,17), "I":(14,4,4,4,4,4,14),
    "J":(7,2,2,2,2,18,12), "K":(17,18,20,24,20,18,17), "L":(16,16,16,16,16,16,31),
    "M":(17,27,21,21,17,17,17), "N":(17,25,21,19,17,17,17), "O":(14,17,17,17,17,17,14),
    "P":(30,17,17,30,16,16,16), "Q":(14,17,17,17,21,18,13), "R":(30,17,17,30,20,18,17),
    "S":(15,16,16,14,1,1,30), "T":(31,4,4,4,4,4,4), "U":(17,17,17,17,17,17,14),
    "V":(17,17,17,17,17,10,4), "W":(17,17,17,21,21,21,10), "X":(17,17,10,4,10,17,17),
    "Y":(17,17,10,4,4,4,4), "Z":(31,1,2,4,8,16,31), ":":(0,4,4,0,4,4,0),
    "/":(1,1,2,4,8,16,16), "-":(0,0,0,31,0,0,0), ".":(0,0,0,0,0,4,4),
}


def label(image, value, x, y, color, scale=1, *, centered=False):
    if centered:
        x -= len(value)*6*scale//2
    for ci, char in enumerate(value.upper()):
        for iy, row in enumerate(GLYPHS.get(char, ())):
            for ix in range(5):
                if row & (16 >> ix):
                    image.rect(x+(ci*6+ix)*scale, y+iy*scale, scale, scale, color)


def export_preview(output, folder):
    catalog = {s["name"]: s for s in output.sprites}
    flipped = {}

    def draw(canvas, spec):
        name, x, y = spec["name"], spec["x"], spec["y"]
        info, image = catalog[name], output.images[name]
        w, h = info["width"], info["height"]
        i = spec["frame"]
        if info["frameCount"] > 1:
            image = image.crop(min(i, info["frameCount"]-1)*w, 0, w, h)
        if spec["anchor"]:
            x, y = x - w * info["pivotX"], y - h * (1 - info["pivotY"])
        if spec["flip"]:
            if name not in flipped:
                mirror = Image(w, h)
                for row in range(h):
                    for col in range(w):
                        a = (row*w+col)*4
                        b = (row*w+w-1-col)*4
                        mirror.data[b:b+4] = image.data[a:a+4]
                flipped[name] = mirror
            image = flipped[name]
        canvas.blit(image, x, y)

    for stage in stages():
        n = stage["number"]
        art = Image(W, H)
        for item in stage["items"]:
            draw(art, item)
        draw(art, place("MonsterChase", 85, FLOOR, 2, anchor=True))
        draw(art, place("PlayerRun", 203, FLOOR, 1, anchor=True))
        for name, x, y in [("StagePanel", 24, 16), ("CoinPanel", 122, 16), ("CoinIcon", 132, 25),
                           ("PauseButton", 738, 16), ("PauseGlyph", 748, 24),
                           ("EffectPanel", 599, 16), ("SpeedShoeIcon" if n != 2 else "SpringShoeIcon", 609, 23),
                           ("TimerTrack", 634, 34), ("SpeedTimerFill" if n != 2 else "SpringTimerFill", 634, 34),
                           ("SlideButton", 24, 286), ("SlideGlyph", 48, 292),
                           ("JumpButton", 704, 286), ("JumpGlyph", 728, 292)]:
            draw(art, place(name, x, y))
        label(art, f"STAGE {n:02}", 68, 27, "dce9fa", centered=True)
        label(art, "012", 151, 27, "f9d378")
        label(art, "SPEED  04" if n != 2 else "SPRING 04", 634, 23, "dce9fa")
        label(art, stage["title"], 400, 24, "bac8da", 2, centered=True)
        label(art, "ESCAPE / CHASE ART", 400, 46, "8095ae", centered=True)
        label(art, "SLIDE", 60, 322, "dce9fa", centered=True)
        label(art, "JUMP", 740, 322, "dce9fa", centered=True)
        art.upscale(3).save(folder / f"Stage{n:02}Note20.png")
        if n == 1:
            for offset in range(0, len(art.data), 4):
                r, g, b = art.data[offset:offset+3]
                luma = (54*r+183*g+19*b)//256
                art.data[offset:offset+3] = bytes((luma,)*3)
            art.upscale(3).save(folder / "Stage01Grayscale.png")


def write_layout(write_if_changed, path):
    write_if_changed(path, json.dumps(dict(stages=list(stages())), indent=2) + "\n")
