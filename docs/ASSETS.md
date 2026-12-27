# 3D asset register

The visual editor includes seven live Blender MCP toy portraits in Scripts/Editor/Portraits. UI/Capsule.png is a generated nine-sliced sprite for the groove, fill and warning tab. Record new audio and effects sources in the [next pass](POLISH_HANDOFF.md).

All linked models were authored, rendered, exported and reimported through live Blender MCP. Each FBX uses one shared material with the [2048 × 1024 atlas](../Art/Textures/Parade.png). Keep Textures alongside Exports. Blender adds sheen and bump for presentation.

## Unity import

The [Unity art folder](../Assets/_PlushParade/Art/) contains Models/Toys (T), Models/Packaging (B), Models/Conveyor (C) and Models/Workshop (S). Keep file names and Unity .meta files stable when updating the FBXs. Materials/Parade_Cotton.mat uses URP Lit with Textures/Parade.png, smoothness 0.17 and zero metallic. Blender-only sheen and bump need visual review.

All 15 model roots use unit scale and zero rotation with hierarchy preservation and axis conversion enabled. Unity coordinates map Blender (x, y, z) to (x, z, y). The box opens toward −Z. Front flap pivot (0, 0.133, −2.054), back (0, 0.441, 2.102), sides (±1.036, 0.437, 0). Use the imported child transforms as the starting pose. The dimensions below use Blender axes.

Open [PlushParade.blend](../Art/Blender/PlushParade.blend) and select the Edit • scene matching each file stem for the editable parts. Studio, Bunny, Friends, Mixed, Three and Six are linked presentation views. The original startup scene remains separate.

| FBX | Model | Detail | Triangles | Preview |
|---|---|---|---:|---|
| [T01_Bunny](../Art/Exports/T01_Bunny.fbx) | Pink bunny | Folded ear and daisy | 4388 | [Bunny](../Art/Previews/Bunny.png) |
| [T02_Chick](../Art/Exports/T02_Chick.fbx) | Yellow chick | Double tuft and beak | 2884 | [Friends](../Art/Previews/Friends.png) |
| [T03_Frog](../Art/Exports/T03_Frog.fbx) | Green frog | Raised eyes | 3418 | [Friends](../Art/Previews/Friends.png) |
| [T04_Bear](../Art/Exports/T04_Bear.fbx) | Brown bear | Round ears | 3472 | [Friends](../Art/Previews/Friends.png) |
| [T05_Elephant](../Art/Exports/T05_Elephant.fbx) | Blue elephant | Wide ears and trunk | 3412 | [Friends](../Art/Previews/Friends.png) |
| [T06_Fox](../Art/Exports/T06_Fox.fbx) | Orange fox | Cream cheek panels | 3720 | [Friends](../Art/Previews/Friends.png) |
| [T07_Cat](../Art/Exports/T07_Cat.fbx) | Purple cat (optional) | Stitched whiskers | 3400 | [Friends](../Art/Previews/Friends.png) |
| [B01_Packing](../Art/Exports/B01_Packing.fbx) | Packing box | Cutout and four hinge pivots | 5828 | [Mixed](../Art/Previews/Mixed.png) |
| [B02_Parcel](../Art/Exports/B02_Parcel.fbx) | Wrapped state | Standalone lid, ribbons, tag and bow assembly | 5144 | [Parade](../Art/Previews/Parade.png) |
| [C01_Straight](../Art/Exports/C01_Straight.fbx) | Conveyor | Eight treads and chevron | 2728 | [Phone](../Art/Previews/Phone.png) |
| [C01_Dock](../Art/Exports/C01_Dock.fbx) | Open rail variant | One port gap | 3104 | [Phone](../Art/Previews/Phone.png) |
| [C02_Corner](../Art/Exports/C02_Corner.fbx) | Quarter bend | 13 radial treads | 7764 | [Six](../Art/Previews/Six.png) |
| [C03_Port](../Art/Exports/C03_Port.fbx) | Port | Guarded bridge | 1932 | [Phone](../Art/Previews/Phone.png) |
| [C04_Lamp](../Art/Exports/C04_Lamp.fbx) | Beacon | Separate lens and housing | 448 | [Phone](../Art/Previews/Phone.png) |
| [S01_Platform](../Art/Exports/S01_Platform.fbx) | Workshop base | Rounded edge trim | 564 | [Three](../Art/Previews/Three.png) |
| O01 | Stitched Together | M2 verified the two-group release and dynamic cost in Core. M4 authors it with live Blender MCP. M7 provides the dynamic cost badge. No obstacle model yet | — | — |

## Assembly dimensions

- Blender metric units, Z up, toy and box front −Y. FBX axes −Z forward and Y up. Toys pivot at floor centre. Bunny measures 0.835 × 0.848 × 1.148 after reduction. Allow 0.95 × 1.026 per toy.
- B01 shell 2.16 × 4.32. Open envelope 2.648 × 4.783. Seat at X ±0.475, Y ±0.513 and ±1.539, Z 0.14. Four flap origins lie on the folds. Rotate sides around Y and ends around X. Short flaps leave a gap, so B02 replaces the assembly for the fully wrapped state. Closing motion remains untested.
- Straight centre pivot, travel +X, length 2, overall width 1.579, tread width 1.268, surface Z 0.225. Dock opens toward +Y. Place port centre at Y 1.13 and box at Y 5.74. Rotate the assembly for the opposite side. Lamp socket seats 0.017 into rail.
- Bend pivot at arc centre, radius 2. Clockwise from (0, 2) to (2, 0). Use 90° rotations for the remaining quadrants. Base 16.6 square, top Z 0.
- [Reimported bunny](../Art/Previews/RoundTrip.png) shows the reduced mesh. Blender checks cover mesh-only content, bounds, triangle totals, origins, UV presence, nonzero polygon normals and texture resolution. Validate winding, surface response, scale and device performance in Unity later.

## UI reference material

[Design inventory and credits](UI.md) · [Button studies](UI/ButtonSprites/) · [Guidance](UI/Guidance.png). Review images and transparent button studies live under docs/UI, outside Unity. Use T01 and B02 for level wins, T01–T02, T04 and C01 for loss and T01–T06 with B02 for the proposed finale. Dedicated Blender renders, obstacle art and production UI import remain M4/M7 work.

## Playable campaign

[Integration and credits](PLAY.md) supersede the pending UI notes above. The scene uses the original toys, boxes and belt, rescaled platform instances and a dynamic outlined thread. Live Blender MCP produced Packed, NoRoom and Parade from the original collections. The Blender source is unchanged.
