# 3D asset register

All items start unbuilt. Update each row with its status and relative source, preview and export paths. Record triangle and material counts after export. The identifiers are working names.

| ID | Model | Distinguishing detail | Status |
|---|---|---|---|
| T01 | Pink bunny | Tall folded ears | First study |
| T02 | Yellow chick | Tuft and orange beak | Planned |
| T03 | Green frog | Raised eye domes | Planned |
| T04 | Brown bear | Round ears, cream muzzle | Planned |
| T05 | Blue elephant | Wide ears and short trunk | Planned |
| T06 | Orange fox | Triangular ears, white cheeks | Planned |
| T07 | Purple cat | Pointed ears, stitched whiskers | Optional seventh species |
| B01 | Packing box | Open shell, front cutout and four hinged flaps | First study |
| B02 | Wrapped state | Ribbon strips, bow and tag on closed B01 | First study |
| C01 | Conveyor | Straight section, bed, rails and direction markings | First study |
| C02 | Conveyor corners | Quarter bend, repeatable endpoints and aligned rails | Planned |
| C03 | Box port | Short connector usable on either side of belt | First study |
| C04 | Warning light | Separate lens and housing for danger state | Planned |
| S01 | Workshop base | Rounded platform and restrained edge trim | Planned |
| O01 | Level 3 obstacle | One approved candidate only | Pending I-01 |

## File layout and checks

- Keep editable files in Art/Blender/, external textures in Art/Textures/, review images in Art/Previews/ and interchange models in Art/Exports/. Create these folders as needed. Keep Blender backups and scratch renders out of Git.
- Use a standard toy footprint as a shared scale reference. Record its dimensions, box cell spacing, belt width, bend radius, pivot and forward axis after the first study.
- Use stable names such as T01_Bunny and B01_Flap_Left. Place each toy origin at its contact point, each flap origin at its hinge and each belt connection on a shared grid. Keep movable pieces separate.
- Prefer FBX for initial interchange. Check one reimport in an isolated Blender scene before bulk export. Inspect scale, orientation, normals, material assignments, relative texture paths, hinge locations and accidental cameras or lights.
- Save a portrait overview and close-up of the kit. Record which assets are authored, reviewed, exported and reimported. Leave Unity verification for the next phase.
