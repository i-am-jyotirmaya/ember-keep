# Emberkeep wardrobe

Run the generator from the project root with Blender in background mode. It uses Blender's bundled NumPy and geometry tools. It needs no scene file or external assets. Tested with Blender 5.3.

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/Wardrobe/Rebuild.py
```

This builds and checks all 30 pieces in a temporary directory and writes the validated files to `Tools/Wardrobe/Outfits`. To update the game assets directly, specify the output directory after `--`.

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/Wardrobe/Rebuild.py -- Assets/Emberkeep/Resources/Emberkeep/Outfits
```

The script skips unchanged files. Existing Unity metadata stays intact. On macOS, use `/Applications/Blender.app/Contents/MacOS/Blender` in place of `blender` if needed.

## Editing an outfit

| Skin | Name | Headgear and cannon |
| --- | --- | --- |
| 0 | Emberkeep | Storm.py |
| 1 | Night Watch | Grove.py |
| 2 | Briar | Grove.py |
| 3 | Frostfall | Storm.py |
| 4 | Thunderbolt | Storm.py |
| 5 | Wildfire | Storm.py |
| 6 | Starlight | Grove.py |
| 7 | Sovereign | Grove.py |

`Finish.py` bakes ambient shading into the pieces from `Grove.py`. `Trim.py` builds the wheel hubs and shield reliefs for skins 1–7. Skin 0 keeps the original wheel and shield designs.

## Portraits

After updating the fitted meshes, run the following from the project root to render the eight transparent 256 × 256 icons. The script reads Pip's mesh, the skin colors from `ProgressBook.cs` and the headgear under `Resources/Emberkeep/Outfits`. It writes the images next to the script, ready to review.

```sh
blender -b --factory-startup --python-exit-code 1 -P Tools/Wardrobe/Portraits.py
```

Copy the approved renders from `Tools/Wardrobe/<id>.png` to `Assets/Emberkeep/Resources/Emberkeep/Outfits/<id>_Portrait.png`. Keep the destination metadata files so the texture import settings stay intact.

## Mesh format

Each `<skin>_<part>.regalia` file contains a little-endian mesh in local Unity coordinates. Fit the mesh to its joint with an identity transform. `Pip` attaches to Pip, `Mortar` to Sun mortar, `Ward` to Ward and the same `Wheel` mesh to all four wheels. The far pair mirrors the near pair at runtime.

1. Two signed 32-bit integers give the vertex count and the total number of triangle indices.
2. Each vertex uses six 32-bit floats for position XYZ and unit normal XYZ.
3. Each vertex then has four bytes of sRGB pigment and alpha. Alpha 255 marks the base finish and 240 marks small glow accents.
4. Signed 32-bit indices in groups of three define the triangles.
