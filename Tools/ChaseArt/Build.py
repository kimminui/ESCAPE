"""Export original art, Unity import metadata and layered OpenRaster sources."""
import argparse
import hashlib
import io
import json
from pathlib import Path
import re
import xml.etree.ElementTree as ET
import zipfile

from Pixel import Image

ROOT = Path(__file__).resolve().parents[2]
PACK = ROOT / "Assets" / "ChaseArt"
SOURCES = Path(__file__).resolve().parent / "Layers"
NAMESPACE = "ESCAPE/ChaseArt/"


def stable_id(key):
    return hashlib.sha256((NAMESPACE + key).encode()).hexdigest()


def asset_key(path, base=PACK.parent):
    # Stable IDs hash this key, so always use "/" to keep Windows output equal to the stored metadata.
    return path.relative_to(base).as_posix()


def write_if_changed(path, data):
    if isinstance(data, str):
        # Keep the checkout's current line endings when the generated text is identical.
        if path.exists() and path.read_text(encoding="utf-8") == data:
            return
        data = data.encode("utf-8")
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.exists() or path.read_bytes() != data:
        path.write_bytes(data)


def base_meta(key):
    return f"fileFormatVersion: 2\nguid: {stable_id(key)[:32]}\n"


def write_meta(path, content):
    write_if_changed(path.with_name(path.name + ".meta"), content)


def layer_entry(name):
    entry = zipfile.ZipInfo(name)
    # Keep the existing OpenRaster archive bytes across platforms.
    entry.create_system = 3
    return entry


def make_folder(path):
    path.mkdir(parents=True, exist_ok=True)
    key = asset_key(path)
    write_meta(path, base_meta(key) + "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n")


def sprite_meta(key, name, size, frame, pivot):
    multiple = frame is not None
    tile_w, tile_h = frame or size
    count = size[0] // tile_w
    entries = [(f"{name}_{i:02d}", stable_id(f"{key}:{i}")[:32],
                int(stable_id(f"{key}:local:{i}")[:15], 16)) for i in range(count)] if multiple else []
    table = "\n" + "".join(f"  - first:\n      213: {file_id}\n    second: {n}\n" for n, _, file_id in entries) if entries else " []\n"
    sub = "\n" if entries else " []\n"
    for i, (n, sid, local) in enumerate(entries):
        sub += f"""    - serializedVersion: 2
      name: {n}
      rect: {{serializedVersion: 2, x: {i*tile_w}, y: 0, width: {tile_w}, height: {tile_h}}}
      alignment: 9
      pivot: {{x: {pivot[0]}, y: {pivot[1]}}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {sid}
      internalID: {local}
      vertices: []
      indices:
      edges: []
      weights: []
"""
    names = "\n" + "".join(f"      {n}: {local}\n" for n, _, local in entries) if entries else " {}\n"
    return base_meta(key) + f"""TextureImporter:
  internalIDToNameTable:{table}  externalObjects: {{}}
  serializedVersion: 13
  mipmaps:
    enableMipMap: 0
    sRGBTexture: 1
  isReadable: 0
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 0
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  spriteMode: {2 if multiple else 1}
  spriteExtrude: 1
  spriteMeshType: 0
  alignment: 9
  spritePivot: {{x: {pivot[0]}, y: {pivot[1]}}}
  spritePixelsToUnits: 32
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 0
  alphaUsage: 1
  alphaIsTransparency: 1
  textureType: 8
  textureShape: 1
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 100
    crunchedCompression: 0
    overridden: 0
  spriteSheet:
    serializedVersion: 2
    sprites:{sub}    outline: []
    physicsShape: []
    bones: []
    spriteID: {stable_id(key + ':sheet')[:32]}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable:{names}  assetBundleName:
  assetBundleVariant:
"""


class Pack:
    def __init__(self):
        self.sprites, self.audio_clips, self.images = [], [], {}
        make_folder(PACK)

    def sprite(self, category, name, image, *, frame=None, pivot=(.5, .5), fps=0, loop=False):
        folder = PACK / category
        make_folder(folder)
        path = folder / (name + ".png")
        key = asset_key(path)
        if name in self.images or not re.fullmatch(r"[A-Z][A-Za-z0-9]+", name):
            raise ValueError(f"Duplicate or invalid sprite name: {name}")
        fw, fh = frame or (image.w, image.h)
        if image.h != fh or image.w % fw or image.w > 2048 or image.h > 2048:
            raise ValueError(f"Invalid horizontal frame layout for {name}")
        if frame and fps <= 0:
            raise ValueError(f"Specify animation rate for {name}")
        write_if_changed(path, image.png())
        write_meta(path, sprite_meta(key, name, (image.w, image.h), frame, pivot))
        self.sprites.append(dict(name=name, category=category, width=fw, height=fh,
                                 frameCount=image.w//fw, pivotX=pivot[0], pivotY=pivot[1], fps=fps, loop=loop, hasTransparency=min(image.data[3::4]) < 255))
        self.images[name] = image

    def source(self, category, name, layers):
        layers = list(layers)
        merged = Image(layers[0][1].w, layers[0][1].h)
        for _, layer in layers:
            if (layer.w, layer.h) != (merged.w, merged.h):
                raise ValueError(f"Mismatched layer sizes for {name}")
            merged.blit(layer)
        root = ET.Element("image", w=str(merged.w), h=str(merged.h), name=name, version="0.0.3")
        stack = ET.SubElement(root, "stack")
        archive = io.BytesIO()
        with zipfile.ZipFile(archive, "w") as z:
            z.writestr(layer_entry("mimetype"), "image/openraster")
            for i, (label, layer) in enumerate(reversed(layers)):
                src = f"data/layer{i:02}.png"
                ET.SubElement(stack, "layer", name=label, src=src, x="0", y="0", opacity="1.0",
                              visibility="visible", attrib={"composite-op": "svg:src-over"})
                z.writestr(layer_entry(src), layer.png())
            z.writestr(layer_entry("stack.xml"), ET.tostring(root, encoding="utf-8"))
            z.writestr(layer_entry("mergedimage.png"), merged.png())
        write_if_changed(SOURCES / category / (name + ".ora"), archive.getvalue())

    def audio(self, name, data, *, loop=False):
        folder = PACK / "Audio"
        make_folder(folder)
        path = folder / (name + ".wav")
        key = asset_key(path)
        write_if_changed(path, data)
        write_meta(path, base_meta(key) + """AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 0
    compressionFormat: 0
    quality: 1
    conversionMode: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 0
""")
        self.audio_clips.append(dict(name=name, loop=loop))

    def manifest(self):
        path = PACK / "ArtManifest.json"
        content = dict(pixelsPerUnit=32, sprites=self.sprites, audio=self.audio_clips)
        write_if_changed(path, json.dumps(content, indent=2) + "\n")
        write_meta(path, base_meta("ChaseArt/ArtManifest.json") + "TextScriptImporter:\n  externalObjects: {}\n")


def main():
    import Audio
    import Characters
    import IntakeCinematic
    import IntakeEnvironment
    import Interface
    import Terrain
    from Preview import export_preview, write_layout

    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview-dir", type=Path, help="Also export three 2400×1080 stage previews.")
    args = parser.parse_args()
    output = Pack()
    for module in (Characters, Terrain, Interface, Audio, IntakeCinematic, IntakeEnvironment):
        module.build(output)
    output.manifest()
    layout = PACK / "PreviewLayout.json"
    write_layout(write_if_changed, layout)
    write_meta(layout, base_meta("ChaseArt/PreviewLayout.json") + "TextScriptImporter:\n  externalObjects: {}\n")
    if args.preview_dir:
        export_preview(output, args.preview_dir)
    print(f"Exported {len(output.sprites)} sprite assets and {len(output.audio_clips)} WAV files.")


if __name__ == "__main__":
    main()
