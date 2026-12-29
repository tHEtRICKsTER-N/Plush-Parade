# 3D asset register

The visual editor includes seven live Blender MCP toy portraits in Scripts/Editor/Portraits. UI/Capsule.png is a generated nine-sliced sprite for the groove, fill and warning tab. Current sound and shader sources are listed below.

All linked models were authored, rendered, exported and reimported through live Blender MCP. Each FBX uses one shared material with the [2048 × 1024 atlas](../Art/Textures/Parade.png). Keep Textures alongside Exports. Blender adds sheen and bump for presentation.

## Unity import

The [Unity art folder](../Assets/_PlushParade/Art/) contains Models/Toys (T), Models/Packaging (B), Models/Conveyor (C) and Models/Workshop (S). Keep file names and Unity .meta files stable when updating the FBXs. Materials/Parade_Cotton.mat uses Stylized/Stylized Lit with Textures/Parade.png. The same palette drives the moving tread. Blender-only sheen and bump need visual review.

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

## Shader, sound and feedback inventory

- The supplied StylizedShader package contributed the Stylized Lit shader and inspector, FX Particle shader and puff texture/material under Assets/StylizedShader. All 15 game models use the cotton material. The separate silhouette material now handles readiness.
- The supplied Free UI Click Sound Effects Pack contributes the Plastic Thin Select 1 button, Wooden Thin 1 landing and Wooden Plastic Negative Back 1 rejection WAVs. Exact source paths live in Workshop.Configure. Confetti and tap graphics are generated in code. The scene has no dependency on the Lana Studio demos.
- The three user-supplied tracks were trimmed into streaming OGG files under Assets/_PlushParade/Audio. Stage order is Button Eyed Afternoons, A Soft Afternoon, Button and Thread. The game copies omit end silence and the long internal gap in Button and Thread. See [music settings](../Documentation/index.html#audio).
- [Level Editor capture](../Documentation/guide/level-editor.png) shows stage three at seed 427. The [Level 2 reference](../Documentation/guide/level-two-reference.png) was supplied for the next environment discussion. The handbook cover and paper texture are local SVG artwork.

## Maple Workshop · Phase 1

[Unity captures and Inspector setup](../Documentation/index.html#maple) · [Editable Blender scene](../Art/Blender/MapleAtelier.blend) · [Maple atlas](../Art/Textures/Maple.png) · [Unity models](../Assets/_PlushParade/Art/Models/Workshop/)

Blender MCP created the original meshes and the 1024 × 512 timber and color atlas in a separate scene. S03–S10 add a two-triangle contact plane to each solid mesh. Counts below exclude these planes. The models have no colliders. Unity uses axis conversion and hierarchy preservation. The importer maps Maple Atelier to Maple.mat, a shared Stylized Lit material. Preserve the imported root and child transforms. Place the floor at Y −0.66 and keep the bench surface at Y 0. The existing S01 platform remains in the legacy fixtures.

| Source | Use | Triangles |
|---|---|---:|
| [S02](../Art/Exports/S02_Floor.fbx) | Maple floor | 12 |
| [S03](../Art/Exports/S03_Bench.fbx) | Workbench, 16.6 square | 932 |
| [S04](../Art/Exports/S04_Shelf.fbx) | Thread shelf | 3,900 |
| [S05](../Art/Exports/S05_Blocks.fbx) | Wooden blocks | 1,344 |
| [S06](../Art/Exports/S06_Guard.fbx) | Guard body and arm | 5,992 |
| [S07](../Art/Exports/S07_Teddy.fbx) | Seated bear | 3,456 |
| [S08](../Art/Exports/S08_Thread.fbx) | Spools and buttons | 2,108 |
| [S09](../Art/Exports/S09_Train.fbx) | Wooden locomotive | 2,856 |
| [S10](../Art/Exports/S10_Rings.fbx) | Stacking rings | 1,884 |
| [S11](../Art/Exports/S11_PackingShade.fbx) | Box contact shadow | 178 |
| [S12](../Art/Exports/S12_Glint.fbx) | Four-point star | 16 |

Blender MCP baked S03–S10 silhouettes into [MapleContact](../Art/Textures/MapleContact.png), a 1024 × 512 RGBA atlas. Remap Grounding to MapleContact.mat and Packing Shade to PackingShade.mat. Both use Stylized/FX Particle. For S06 use the separate rig below. Export other solids with their Contact child and keep the alpha channel on S11. The [earlier scene](../Art/Blender/MapleWorkshop.blend) preserves the first prototype.

For individual exports restore the chosen mesh origin to the scene origin first. The source meshes are spaced apart for inspection. No new sound effects in this phase.

## Character audio and outer silhouettes

Sound generated six original effects. The [mono WAVs](../Assets/_PlushParade/Audio/Calls/) use 24 kHz 16-bit PCM. Trimmed, balanced and faded each clip. The bunny squeak lasts 194 ms, chick peep 107 ms, frog croak 315 ms, miniature elephant trumpet 347 ms, fox yip 214 ms and cat meow 336 ms. Bear is unassigned. Sound blocked that clip. [Preview](../Documentation/guide/Calls.wav).

[Silhouette.shader](../Assets/_PlushParade/Art/Silhouette.shader) reads [the distance atlas](../Assets/_PlushParade/Art/Textures/Silhouettes.png) using Silhouette.mat. The editor projects T01–T07 into 128-pixel tiles on a 512 × 256 linear texture. The shared cotton shader stays unchanged. See the [baking workflow](../Documentation/index.html#presentation).

## Interactive nutcracker

[SalutingGuard.blend](../Art/Blender/SalutingGuard.blend) supersedes the static S06 in MapleAtelier. Blender MCP split the original guard into GuardBody (5,568 triangles) and SaluteArm (424), with a stationary two-triangle shadow under GuardRig. Preserve the arm origin at the shoulder. Export Glint separately to S12. The three reused stars and guard solids share Maple.mat. The contact plane uses MapleContact.mat.

Sound generated a new wooden clack. The trimmed [mono PCM clip](../Assets/_PlushParade/Audio/GuardClack.wav) is 185 ms at 24 kHz. Feedback plays it at 0.55 gain, 160 ms into the salute. The [preview](../Documentation/guide/guard-salute.mp4) combines sampled Unity frames with the effect at its cue.

## Power-up prototype

[Catalog.asset](../Assets/_PlushParade/PowerUps/Catalog.asset) references Hint, Thimble, Scissors, Spyglass and Stopper definitions in the same directory. Parade assigns the catalog to GameBootstrap. The temporary tray reuses the existing HUD font and groove sprite. The preview uses translucent labels. No production tool meshes, icons or audio have been added at the gameplay checkpoint.

## Sewing Tray studies

The [interactive comparison](../Documentation/guide/tray-review.html) contains editable SVG icon studies and CSS layouts. The tray-level PNGs show the three seed 427 boards. The tray-clear variants show levels 2 and 3 with the lower props hidden. [Tray options](../Documentation/guide/tray-options.png) shows the default comparison. These files are documentation only.

## Button Garland · option B

The [main Blender scene](../Art/Blender/ButtonGarland.blend) contains five original miniature tools. The [articulated Scissors](../Art/Blender/SnipRig.blend) supplies East, West and Pivot in SnipRig.fbx. Keep the pivots at the hinge. The original single-mesh version is the icon pose. Each prefab uses [Enamel.mat](../Assets/_PlushParade/PowerUps/Materials/Enamel.mat) with Stylized Lit and the 16-color Enamel.asset palette. Import the transparent 256 × 256 renders as single sprites with mipmaps off.

| Tool | Render | Activation |
|---|---|---|
| Hint | [Lens](../Assets/_PlushParade/PowerUps/Icons/Hint.png) | Magnifier travels to the suggested group |
| Thimble | [Enamel thimble](../Assets/_PlushParade/PowerUps/Icons/Thimble.png) | Single release |
| Scissors | [Brass hinge](../Assets/_PlushParade/PowerUps/Icons/Scissors.png) | Blades close around the pivot |
| Spyglass | [Telescope](../Assets/_PlushParade/PowerUps/Icons/Spyglass.png) | Experimental ghost preview |
| Stopper | [Wooden button](../Assets/_PlushParade/PowerUps/Icons/Stopper.png) | Experimental catch skip |

The three original Sound recordings have not transferred to the project. Null Sound fields use the existing interface click. See the [integration notes](NEXT_SESSION.md).
