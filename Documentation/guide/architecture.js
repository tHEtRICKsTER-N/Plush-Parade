/* Interactive Script Architecture Map for Plush Parade.
 * Works offline (file://) with zero external dependencies.
 * All edges verified against C# source, .asmdef boundaries, Parade.unity, and Graphify output.
 */
(() => {
    const svg = document.getElementById('arch-svg');
    const inspector = document.getElementById('arch-inspector');
    const tourBar = document.getElementById('arch-tour-bar');
    if (!svg || !inspector || !tourBar) return;

    const NS = 'http://www.w3.org/2000/svg';
    const el = (tag, attrs = {}, parent = null) => {
        const n = document.createElementNS(NS, tag);
        for (const [k, v] of Object.entries(attrs)) n.setAttribute(k, String(v));
        if (parent) parent.appendChild(n);
        return n;
    };

    const ZONE_STYLE = {
        boss:    { fill: '#fbe9e4', stroke: '#bc321e', title: '#8e2213' },
        core:    { fill: '#fff4d4', stroke: '#a67100', title: '#6e4900' },
        data:    { fill: '#e5f3f1', stroke: '#1b7a72', title: '#135953' },
        runtime: { fill: '#f2edf6', stroke: '#4d3a63', title: '#38294a' },
        editor:  { fill: '#ede8f2', stroke: '#6c5880', title: '#4b3b5c', dash: '8 5' }
    };

    const ZONES = [
        { id: 'boss', x: 24, y: 52, w: 368, h: 262, title: '1 · THE BOSS  (Director)', sub: 'Reads taps, runs the clock & wires the whole game' },
        { id: 'core', x: 424, y: 52, w: 368, h: 262, title: '2 · THE BRAIN  (Pure C# Rules)', sub: 'PlushParade.Core · Zero Unity code allowed!' },
        { id: 'data', x: 824, y: 52, w: 352, h: 262, title: '3 · LEVEL BUILDERS & DATA', sub: 'Creates puzzles, conveyor track & tool cards' },
        { id: 'runtime', x: 24, y: 378, w: 1152, h: 318, title: '4 · SCREEN, SOUND & MOTION  (What You See & Hear)', sub: 'Follows orders from The Boss & The Brain — never changes puzzle rules' },
        { id: 'editor', x: 24, y: 744, w: 1152, h: 158, title: '5 · BACKSTAGE TOOLS  (Unity Editor Only)', sub: 'PlushParade.Editor · Helps build levels & UI · NEVER shipped in the game build' }
    ];

    const LANES = [
        { x: 42, y: 428, w: 396, h: 250, title: 'A · 3D Board & Plushies' },
        { x: 454, y: 428, w: 344, h: 250, title: 'B · 2D HUD & Buttons' },
        { x: 814, y: 428, w: 344, h: 250, title: 'C · Sound, Juice & Room' }
    ];

    // All 35 C# scripts in PlushParade.Core, PlushParade.Runtime, and PlushParade.Editor
    const NODES = [
        // Gameplay portions of the partial class. Front end files are in the launch chapter.
        {
            id: 'GameBootstrap', file: 'GameBootstrap.cs', label: 'GameBootstrap', sub: '★ MAIN SCRIPT · Taps, clock & levels',
            zone: 'boss', asm: 'Runtime', scene: 'Parade.unity → "Plush Parade"', star: true,
            x: 42, y: 106, w: 332, h: 72,
            path: '../Assets/_PlushParade/Scripts/Runtime/GameBootstrap.cs',
            job: 'Start() loads the menu, audio and controls. Tap to Play calls StartRun() to choose the campaign seed and Load() to build the stage. Update() routes taps to the active screen and advances the board only during play.',
            analogy: 'Like the game show host (or Minecraft\'s main server loop): it doesn\'t animate every pixel itself, and it doesn\'t invent the rulebook — it holds the mic, listens to the player, asks the referee what\'s legal, and tells every department what happens next.',
            methods: ['Start()', 'StartRun()', 'Load()', 'Fit()', 'Update()', 'FrontEndInput()', 'Press()', 'Deliver()', 'Show()', 'Submit()']
        },
        {
            id: 'GameBootstrapTools', file: 'GameBootstrap.Tools.cs', label: '.Tools.cs', sub: 'Power-ups & targeting',
            zone: 'boss', asm: 'Runtime', scene: 'Part of GameBootstrap', partial: true,
            x: 42, y: 194, w: 160, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Tools.cs',
            job: 'Second piece of the GameBootstrap class. Manages the 5 sewing power-up buttons, pauses the belt while you pick a box, draws ghost Spyglass lap predictions and "+gain" badges, and runs the Development Build "Tools" menu scenarios.',
            analogy: 'Like the power-up desk next to the game show host — same host, just another folder of index cards so one file doesn\'t get too huge to read.',
            methods: ['BuildTools()', 'ToolInput()', 'SelectTool()', 'Activate()', 'LateUpdate()', 'PrepareScenario()']
        },
        {
            id: 'GameBootstrapGarland', file: 'GameBootstrap.Garland.cs', label: '.Garland.cs', sub: 'Buttons, lessons & FX',
            zone: 'boss', asm: 'Runtime', scene: 'Part of GameBootstrap', partial: true,
            x: 214, y: 194, w: 160, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Garland.cs',
            job: 'Builds the stitched Button Garland ribbon, one-time tool lessons and the flying model and stars that appear when you use a tool. GameBootstrap.Settings.cs handles audio and vibration.',
            analogy: 'Like the host\'s costume & special-effects binder: it makes the power-up buttons look cute, remembers if you muted sound, and fires sparkles when you snip a stitch.',
            methods: ['MakeGarland()', 'StyleButton()', 'Lesson()', 'PlayTool()']
        },

        // 2. THE BRAIN (Pure C# Core)
        {
            id: 'GameSession', file: 'GameSession.cs', label: 'GameSession', sub: '★ REFEREE · Rules & ticks',
            zone: 'core', asm: 'Core', scene: 'Created in code per level', star: true,
            x: 442, y: 106, w: 192, h: 72,
            path: '../Packages/com.plushparade.core/Runtime/GameSession.cs',
            job: 'The pure-C# referee. Decides whether your tap is allowed (TryRelease), reserves belt space immediately so fast taps can\'t overbook, steps the belt clockwise every 180 ms (Advance), seals 8-toy boxes, checks Win / Blocked-Lap Loss, and records GameEvents for Unity to animate.',
            analogy: 'Like the chess referee writing moves on a clipboard with zero graphics. Because it has NO Unity code, the Level Editor and 70+ automated tests can run a whole game in a millisecond!',
            methods: ['TryRelease()', 'Advance()', 'Step()', 'DrainEvents()', 'BlockedLap']
        },
        {
            id: 'PowerUps', file: 'PowerUps.cs', label: 'PowerUps.cs', sub: 'Same class · 5 tools',
            zone: 'core', asm: 'Core', scene: 'Part of GameSession', partial: true,
            x: 644, y: 106, w: 130, h: 72,
            path: '../Packages/com.plushparade.core/Runtime/PowerUps.cs',
            job: 'Second half of GameSession. Handles the 5 tools (Hint, Thimble, Scissors, Spyglass, Stopper) and the 1-info + 1-board-change allowance per attempt. Uses secret cloned copies of the game to look ahead without touching the real board.',
            analogy: 'Like a coach testing plays on a mini whiteboard before calling the real move — the real players never see the test copies!',
            methods: ['Use()', 'Eligible()', 'PredictedCatches()', 'Suggest()', 'Refill()']
        },
        {
            id: 'GameState', file: 'GameState.cs', label: 'GameState', sub: 'Scoreboard, slots & events',
            zone: 'core', asm: 'Core', scene: 'Owned by GameSession',
            x: 442, y: 194, w: 148, h: 68,
            path: '../Packages/com.plushparade.core/Runtime/GameState.cs',
            job: 'The live memory snapshot of a match: belt slots, boxes (BoxState), occupancy, tick count, fractional tick (Fraction), win/loss status, Preview() math (used for both taps and outlines!), and the GameEvent receipt class.',
            analogy: 'Like the scoreboard and game board pieces sitting on the table — it knows exactly which plushie is where right now, and lets the HUD peek without accidentally cheating.',
            methods: ['Preview()', 'Snapshot()', 'BoxState.Reserve()', 'BoxState.Collect()', 'GameEvent']
        },
        {
            id: 'Definitions', file: 'Definitions.cs', label: 'Definitions', sub: 'Rules & checks',
            zone: 'core', asm: 'Core', scene: 'Pure C# data & checks',
            x: 600, y: 194, w: 104, h: 68,
            path: '../Packages/com.plushparade.core/Runtime/Definitions.cs',
            job: 'Defines what a level IS (Group, BoxDefinition, LevelDefinition) plus LevelValidator and CampaignValidator (checks unique IDs/ports, max 8 toys/box, totals divisible by 8, and Stage-3-only buried stitch).',
            analogy: 'Like the rulebook page that says "every team needs 8 players and no two players can stand on the same square" before a match can start.',
            methods: ['LevelDefinition', 'BoxDefinition', 'Group', 'LevelValidator', 'CampaignValidator']
        },
        {
            id: 'Species', file: 'Species.cs', label: 'Species', sub: 'IDs 1–7',
            zone: 'core', asm: 'Core', scene: 'Pure C# enum',
            x: 714, y: 194, w: 60, h: 68,
            path: '../Packages/com.plushparade.core/Runtime/Species.cs',
            job: 'The master list of animal IDs: Bunny=1, Chick=2, Frog=3, Bear=4, Elephant=5, Fox=6, Cat=7. Used everywhere so rules, audio clips, portraits, and 3D models never mix up a frog with a fox!',
            analogy: 'Like jersey numbers for a sports team: every part of the game agrees that #3 is always Frog.',
            methods: ['enum Species']
        },

        // 3. LEVEL BUILDERS & DATA
        {
            id: 'PuzzleGenerator', file: 'PuzzleGenerator.cs', label: 'PuzzleGenerator', sub: 'Shuffles & tests win',
            zone: 'data', asm: 'Runtime', scene: 'Static helper',
            x: 842, y: 104, w: 152, h: 62,
            path: '../Assets/_PlushParade/Scripts/Runtime/PuzzleGenerator.cs',
            job: 'Turns a stage number (1–3) + seed into a playable puzzle. Shuffles the animal palette, tries up to 16 pair/box swaps, and runs a secret replay of a known solution (CanWin) inside GameSession so every level is guaranteed winnable.',
            analogy: 'Like a level shuffler that deals a deck of cards, secretly plays out a winning game to prove it\'s fair, and only then hands you the deck!',
            methods: ['Generate()', 'CanWin()', 'Replay()', 'FillOriginal()']
        },
        {
            id: 'RouteBuilder', file: 'RouteBuilder.cs', label: 'RouteBuilder', sub: 'Lays belt, tiles & docks',
            zone: 'data', asm: 'Runtime', scene: 'Static helper',
            x: 1006, y: 104, w: 152, h: 62,
            path: '../Assets/_PlushParade/Scripts/Runtime/RouteBuilder.cs',
            job: 'Builds the whole 3D track from scratch at runtime: workbench platform, straight/dock/corner/bridge pieces, dock anchors, and evenly spaced clockwise belt slots (Distribute).',
            analogy: 'Like an auto-track builder in a racing game that snaps all the road tiles together and marks every pit stop before the race begins.',
            methods: ['Build()', 'Distribute()']
        },
        {
            id: 'LevelAsset', file: 'LevelAsset.cs', label: 'LevelAsset', sub: 'Level data card',
            zone: 'data', asm: 'Runtime', scene: 'ScriptableObject (temp or saved)',
            x: 842, y: 178, w: 102, h: 56,
            path: '../Assets/_PlushParade/Scripts/Runtime/LevelAsset.cs',
            job: 'Unity data card holding a BoardLayout reference, belt speed (180 ms/slot), and front-to-back box groups. Convert() translates it into a pure-C# LevelDefinition for GameSession.',
            analogy: 'Like a recipe index card — it lists ingredients in Unity\'s format, and Convert() translates it into chef (Core) language.',
            methods: ['Convert()', 'Row', 'Contents']
        },
        {
            id: 'BoardLayout', file: 'BoardLayout.cs', label: 'BoardLayout', sub: 'Track slots',
            zone: 'data', asm: 'Runtime', scene: 'On generated Route root',
            x: 952, y: 178, w: 102, h: 56,
            path: '../Assets/_PlushParade/Scripts/Runtime/BoardLayout.cs',
            job: 'Stores the conveyor slot transforms, dock references (box + port), board dimensions, and a smooth closed Catmull-Rom curve (Point) through every slot.',
            analogy: 'Like the stadium map marking where each lane checkpoint and pit-stop door sits.',
            methods: ['Index()', 'Point()', 'Dock']
        },
        {
            id: 'LevelChecks', file: 'LevelChecks.cs', label: 'LevelChecks', sub: 'Safety checker',
            zone: 'data', asm: 'Runtime', scene: 'Used by Editor & tests',
            x: 1062, y: 178, w: 96, h: 56,
            path: '../Assets/_PlushParade/Scripts/Runtime/LevelChecks.cs',
            job: 'Runs safety checks for LevelStudio, Inspectors, and tests: checks clockwise slot order, overlapping boxes, dock spacing, missing ports, and calls Core\'s LevelValidator / CampaignValidator.',
            analogy: 'Like the building safety inspector walking around with a clipboard making sure no box overlaps the conveyor track.',
            methods: ['Campaign()', 'Level()', 'CheckRoute()']
        },
        {
            id: 'PowerUpCatalog', file: 'PowerUpCatalog.cs', label: 'PowerUpCatalog', sub: 'Tool list',
            zone: 'data', asm: 'Runtime', scene: 'Asset → Catalog.asset',
            x: 842, y: 246, w: 108, h: 50,
            path: '../Assets/_PlushParade/Scripts/Runtime/PowerUpCatalog.cs',
            job: 'Asset listing all 5 PowerUpDefinition cards plus the Hint AI search budget (default 32 branches). Referenced directly on GameBootstrap in Parade.unity.',
            analogy: 'Like the shop menu folder that holds all 5 power-up trading cards.',
            methods: ['Find()', 'hintBranches']
        },
        {
            id: 'PowerUpDefinition', file: 'PowerUpDefinition.cs', label: 'PowerUpDef', sub: '1 tool card',
            zone: 'data', asm: 'Runtime', scene: 'Assets in PowerUps/',
            x: 958, y: 246, w: 118, h: 50,
            path: '../Assets/_PlushParade/Scripts/Runtime/PowerUpDefinition.cs',
            job: 'Settings card for one power-up: caption, unlock stage, starting charges, animation duration, experimental toggle, icon sprite, 3D model, sound clip, and sparkle ref.',
            analogy: 'Like a single Pokémon/item card listing its name, icon, sound, and how fast its animation plays.',
            methods: ['tool', 'caption', 'stage', 'charges', 'duration']
        },
        {
            id: 'Campaign', file: 'Campaign.cs', label: 'Campaign', sub: 'Legacy list',
            zone: 'data', asm: 'Runtime', scene: 'Asset → Data/Campaign.asset',
            x: 1084, y: 246, w: 74, h: 50,
            path: '../Assets/_PlushParade/Scripts/Runtime/Campaign.cs',
            job: 'Legacy catalogue pointing to 3 saved test LevelAssets with expected box/slot counts and species. Used by Editor validators and automated regression tests (not the live seeded campaign).',
            analogy: 'Like an archive binder of the original 3 practice puzzles used to double-check that nothing breaks.',
            methods: ['Stages', 'Stage']
        },

        // 4A. 3D BOARD & TOYS
        {
            id: 'BoardPresenter', file: 'BoardPresenter.cs', label: 'BoardPresenter', sub: '3D Stage Manager · picks taps & plays events',
            zone: 'runtime', asm: 'Runtime', scene: 'Created in Load()',
            x: 60, y: 462, w: 360, h: 66,
            path: '../Assets/_PlushParade/Scripts/Runtime/BoardPresenter.cs',
            job: 'Translates pure-C# rules into the 3D world. Spawns the boxes & conveyor lamps, maps raycasts to box IDs (Pick), consumes every GameEvent (Apply), glides riders smoothly between ticks (Draw), and toggles outer-rim silhouettes.',
            analogy: 'Like the movie director\'s stage manager: the referee says "3 chicks left box A", and the stage manager grabs those exact 3D plushies and cues their jump!',
            methods: ['Pick()', 'Apply()', 'Draw()', 'RefreshOutlines()', 'Lamps()', 'Dispose()']
        },
        {
            id: 'PackingView', file: 'PackingView.cs', label: 'PackingView', sub: '1 box · jump & wrap',
            zone: 'runtime', asm: 'Runtime', scene: '1 per box (runtime)',
            x: 60, y: 548, w: 120, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/PackingView.cs',
            job: 'Controls one packing box in 3D: seats up to 8 plushies, lines up departing toys, jumps arriving toys into place (calling Feedback.Land), shakes on a rejected tap, draws the gold stitch loop, and folds the cardboard flaps into a wrapped gift parcel!',
            analogy: 'Like a tiny puppeteer running one box: lining up toys at the door, folding flaps, and shaking the box "nope!" when it\'s blocked.',
            methods: ['Take()', 'Dispatch()', 'Launch()', 'Receive()', 'Wrap()', 'Shake()', 'Highlight()']
        },
        {
            id: 'MovingBelt', file: 'MovingBelt.cs', label: 'MovingBelt', sub: 'Scrolling belt mesh',
            zone: 'runtime', asm: 'Runtime', scene: '1 per board (runtime)',
            x: 190, y: 548, w: 112, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/MovingBelt.cs',
            job: 'Builds and updates the dynamic conveyor slats and arrow chevrons every frame using the same fractional tick as the riding toys, so arrows never drift out from under a plushie.',
            analogy: 'Like an animated treadmill painted with arrows that always keeps each toy standing squarely on its own step.',
            methods: ['Draw()', 'Seat()', 'Dispose()']
        },
        {
            id: 'DepartureCalls', file: 'DepartureCalls.cs', label: 'DepartureCalls', sub: '1 call per group',
            zone: 'runtime', asm: 'Runtime', scene: 'Owned by BoardPresenter',
            x: 312, y: 548, w: 108, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/DepartureCalls.cs',
            job: 'Remembers the first toy ID in each released group (or each half of a stitched pair) so 4 chicks stepping out together make ONE cute chirp instead of 4 overlapping ones.',
            analogy: 'Like a choir leader tapping only the first singer in each row so the team shouts together once.',
            methods: ['Consume()']
        },

        // 4B. 2D HUD & BUTTONS
        {
            id: 'HudPresenter', file: 'HudPresenter.cs', label: 'HudPresenter', sub: 'HUD Brain · words, colors & hints',
            zone: 'runtime', asm: 'Runtime', scene: 'Created in Start()',
            x: 472, y: 462, w: 308, h: 66,
            path: '../Assets/_PlushParade/Scripts/Runtime/HudPresenter.cs',
            job: 'Reads GameState and decides what the UI should SAY: "3/8", Mint/Gold/Coral meter color, "Full · Wait" warnings, tutorial hand placement, stitched-pair cost badge, and exact Win/Lose/Pause/Finale dialog text.',
            analogy: 'Like the scoreboard announcer: it reads the referee\'s numbers and writes the right message onto the giant screen.',
            methods: ['Begin()', 'Refresh()', 'Dialog()']
        },
        {
            id: 'HudView', file: 'HudView.cs', label: 'HudView', sub: 'Buttons, meter & cards',
            zone: 'runtime', asm: 'Runtime', scene: 'Parade.unity → "Hud" prefab',
            x: 472, y: 548, w: 152, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/HudView.cs',
            job: 'Owns the Unity UI references on the Hud prefab: top bar, occupancy meter, warnings, confetti burst, dialog cards, and press/rebound button animation (CandyButton). Also tells GameBootstrap if a tap landed on UI.',
            analogy: 'Like the physical dashboard with real push-buttons, blinking lights, and confetti cannons — it waits for HudPresenter to tell it what to display.',
            methods: ['Fit()', 'Gauge()', 'Show()', 'Flash()', 'Down()', 'Up()', 'CoversDecoration()']
        },
        {
            id: 'DevelopmentHud', file: 'DevelopmentHud.cs', label: 'DevelopmentHud', sub: 'FPS & WIN (Dev only)',
            zone: 'runtime', asm: 'Runtime', scene: 'Added by HudView if Dev Build',
            x: 634, y: 548, w: 146, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/DevelopmentHud.cs',
            job: 'Attaches automatically ONLY when Development Build is enabled. Draws the live FPS pill (stays visible on dialogs) and the mint "WIN" shortcut button for quick testing.',
            analogy: 'Like secret tester goggles — invisible to normal players, super handy while building the game.',
            methods: ['Available', 'Setup()', 'Update()']
        },
        {
            id: 'TapGuide', file: 'TapGuide.cs', label: 'TapGuide', sub: 'Tutorial glove',
            zone: 'runtime', asm: 'Runtime', scene: 'Created by HudPresenter',
            x: 472, y: 626, w: 90, h: 44,
            path: '../Assets/_PlushParade/Scripts/Runtime/TapGuide.cs',
            job: 'Draws the animated white pointing glove and expanding gold tap ring in code (no sprite sheet needed!) until your first accepted tap.',
            analogy: 'Like the helpful cartoon finger in a mobile game showing "tap right here!"',
            methods: ['OnPopulateMesh()']
        },
        {
            id: 'GarlandButton', file: 'GarlandButton.cs', label: 'GarlandButton', sub: 'Round button',
            zone: 'runtime', asm: 'Runtime', scene: 'Created by .Garland.cs',
            x: 569, y: 626, w: 106, h: 44,
            path: '../Assets/_PlushParade/Scripts/Runtime/GarlandButton.cs',
            job: 'Draws each padded pastel round power-up button — including its dashed cream stitches, charge dot, selected glow, and little padlock — in a single lightweight mesh.',
            analogy: 'Like a tiny sewing machine that stitches a custom button shape right on screen.',
            methods: ['Style()', 'OnPopulateMesh()']
        },
        {
            id: 'PortraitFrame', file: 'PortraitFrame.cs', label: 'PortraitFrame', sub: 'Screen fit',
            zone: 'runtime', asm: 'Runtime', scene: 'Math struct',
            x: 682, y: 626, w: 98, h: 44,
            path: '../Assets/_PlushParade/Scripts/Runtime/PortraitFrame.cs',
            job: 'Calculates phone safe-area margins (for notches/dynamic islands), UI scale, and orthographic camera zoom so the board fits tall phones and wide tablets alike.',
            analogy: 'Like an automatic picture-frame adjuster that fits your photo cleanly on any screen size.',
            methods: ['FitCamera()', 'Board', 'Scale']
        },

        // 4C. SOUND, JUICE & ROOM
        {
            id: 'Feedback', file: 'Feedback.cs', label: 'Feedback', sub: 'Music, voices, shake, puffs & haptics',
            zone: 'runtime', asm: 'Runtime', scene: 'Parade.unity → "Plush Parade"',
            x: 832, y: 462, w: 308, h: 66,
            path: '../Assets/_PlushParade/Scripts/Runtime/Feedback.cs',
            job: 'All game feel lives here: crossfades stage music, queues animal voice calls across 3 speakers (staggered 140 ms), plays clicks/clacks, bursts cotton landing puffs, shakes the camera, and triggers Android/iOS haptics.',
            analogy: 'Like the game\'s DJ + foley artist + rumble pack rolled into one! Removing it wouldn\'t break the rules, it would just make the game quiet.',
            methods: ['Setup()', 'PlayMusic()', 'Call()', 'Land()', 'GuardClack()', 'Impact()', 'ResetBoard()']
        },
        {
            id: 'TapSplash', file: 'TapSplash.cs', label: 'TapSplash', sub: 'Tap burst',
            zone: 'runtime', asm: 'Runtime', scene: 'Created by Feedback',
            x: 832, y: 548, w: 100, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/TapSplash.cs',
            job: 'Draws a crisp 0.32-second blue-and-white starburst right where your finger touches the screen, recycling a fixed ring of 6 bursts so nothing lags.',
            analogy: 'Like little sparks flying out wherever your finger taps the screen.',
            methods: ['Burst()', 'OnPopulateMesh()']
        },
        {
            id: 'WorkshopRoom', file: 'WorkshopRoom.cs', label: 'WorkshopRoom', sub: 'Bench props',
            zone: 'runtime', asm: 'Runtime', scene: 'Serialized on GameBootstrap',
            x: 942, y: 548, w: 102, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/WorkshopRoom.cs',
            job: 'Spawns the maple workshop floor, box contact shadows, and stage decorations (like stacking rings), fitting them into leftover screen corners and hiding lower props during hints.',
            analogy: 'Like the cozy set decorator putting cute props around the edge of the board — without ever blocking the game!',
            methods: ['Build()', 'Fit()', 'ShowLower()', 'TrySalute()', 'ClipTarget()']
        },
        {
            id: 'GuardView', file: 'GuardView.cs', label: 'GuardView', sub: 'Nutcracker',
            zone: 'runtime', asm: 'Runtime', scene: 'Created by WorkshopRoom',
            x: 1054, y: 548, w: 86, h: 68,
            path: '../Assets/_PlushParade/Scripts/Runtime/GuardView.cs',
            job: 'Easter-egg toy guard! Checks if you tapped his screen box (no physics collider needed), makes him hop, salute his hat, pop 3 gold glint stars, and play GuardClack.wav — never touches GameSession.',
            analogy: 'Like a fun background critter in a platformer that waves when you poke it, just for smiles.',
            methods: ['Fit()', 'TrySalute()', 'Reset()']
        },

        // 5. BACKSTAGE EDITOR TOOLS
        {
            id: 'LevelStudio', file: 'LevelStudio.cs', label: 'LevelStudio', sub: 'Level Editor window (Ctrl+Shift+L)',
            zone: 'editor', asm: 'Editor', scene: 'Unity menu · Editor only',
            x: 42, y: 800, w: 208, h: 82,
            path: '../Assets/_PlushParade/Scripts/Editor/LevelStudio.cs',
            job: 'Custom Unity window to preview generated stages, roll/pin seeds, edit box stacks front-to-back, copy/paste boxes, validate issues, and run an isolated "Test level" simulation using the exact same GameSession!',
            analogy: 'Like Mario Maker mode inside Unity — build and playtest a level right inside the editor without touching the live game.',
            methods: ['Open()', 'Generate()', 'Pin()', 'StartTrial()', 'DrawBoard()', 'Inspector()']
        },
        {
            id: 'Inspectors', file: 'Inspectors.cs', label: 'Inspectors', sub: 'Custom Inspector UIs & gizmos',
            zone: 'editor', asm: 'Editor', scene: 'Unity Inspector · Editor only',
            x: 269, y: 800, w: 208, h: 82,
            path: '../Assets/_PlushParade/Scripts/Editor/Inspectors.cs',
            job: 'Upgrades Unity\'s Inspector for LevelAsset, Campaign, and BoardLayout assets — adds Sync Boxes, Validate buttons, and draws cyan slot numbers & direction arrows in Scene view.',
            analogy: 'Like turning boring spreadsheet settings into a tidy control panel with warning lights.',
            methods: ['LevelInspector', 'CampaignInspector', 'LayoutInspector']
        },
        {
            id: 'Workshop', file: 'Workshop.cs', label: 'Workshop', sub: 'Scene & asset setup helper',
            zone: 'editor', asm: 'Editor', scene: 'Unity menu · Editor only',
            x: 496, y: 800, w: 208, h: 82,
            path: '../Assets/_PlushParade/Scripts/Editor/Workshop.cs',
            job: 'Editor setup helper that locates models/audio clips, wires references onto GameBootstrap & Feedback, creates missing legacy Campaign/Level assets, and initially built Parade.unity.',
            analogy: 'Like the backstage roadie who plugs in all the cables, instruments, and microphones before the show.',
            methods: ['Model()', 'Create()', 'Configure()', 'BuildScene()']
        },
        {
            id: 'InterfaceFactory', file: 'InterfaceFactory.cs', label: 'InterfaceFactory', sub: 'Builds Hud.prefab & sprites',
            zone: 'editor', asm: 'Editor', scene: 'Called by Workshop · Editor only',
            x: 723, y: 800, w: 208, h: 82,
            path: '../Assets/_PlushParade/Scripts/Editor/InterfaceFactory.cs',
            job: 'Generates the rounded/stitched UI sprites, Hud.prefab hierarchy, confetti templates, and Thread.mat material.',
            analogy: 'Like the print shop backstage that cuts out all the cardboard buttons and confetti before opening night.',
            methods: ['Create()', 'Decorate()', 'ConfigurePortrait()', 'Thread()']
        },
        {
            id: 'SilhouetteBaker', file: 'SilhouetteBaker.cs', label: 'SilhouetteBaker', sub: 'Bakes outer-rim texture atlas',
            zone: 'editor', asm: 'Editor', scene: 'Unity menu · Editor only',
            x: 950, y: 800, w: 208, h: 82,
            path: '../Assets/_PlushParade/Scripts/Editor/SilhouetteBaker.cs',
            job: 'Projects all 7 animal 3D meshes into a 4×2 signed-distance atlas (Silhouettes.png) so ready-to-tap toys show a crisp OUTER outline without messy lines across their eyes and stitches.',
            analogy: 'Like stamping each plushie\'s shadow onto a sticker sheet so the game knows where to draw its bright rim.',
            methods: ['Bake()', 'Tile()']
        }
    ];

    const byId = Object.fromEntries(NODES.map(n => [n.id, n]));

    // Edges verified directly from source code (no Graphify namespace/collision false positives!).
    // `core: true` = shown in Big Picture mode (clean, glanceable story).
    // All edges are shown in "All Connections" mode and during click-spotlight!
    const EDGES = [
        // Big Picture backbone (clean orthogonal paths)
        { from: 'GameBootstrap', to: 'GameSession', core: true, label: 'Ask rules', lx: 408, ly: 127, d: 'M374,142 L442,142' },
        { from: 'GameBootstrap', to: 'PuzzleGenerator', core: true, label: 'Generate()', lx: 690, ly: 36, d: 'M352,106 L352,36 L918,36 L918,104' },
        { from: 'GameBootstrap', to: 'RouteBuilder', core: true, label: 'Build()', lx: 1004, ly: 36, d: 'M352,36 L1082,36 L1082,104' },
        { from: 'GameBootstrap', to: 'BoardPresenter', core: true, label: 'events & Draw()', lx: 192, ly: 348, d: 'M146,262 L146,348 L240,348 L240,462' },
        { from: 'GameBootstrap', to: 'HudPresenter', core: true, label: 'Refresh() & Dialog()', lx: 522, ly: 358, d: 'M294,262 L294,358 L626,358 L626,462' },
        { from: 'GameBootstrap', to: 'Feedback', core: true, label: 'music, taps, FX', lx: 912, ly: 334, d: 'M338,262 L338,334 L986,334 L986,462' },
        { from: 'GameSession', to: 'GameState', core: true, d: 'M516,178 L516,194' },
        { from: 'GameSession', to: 'Definitions', core: true, d: 'M595,178 L595,186 L652,186 L652,194' },
        { from: 'BoardPresenter', to: 'PackingView', core: true, d: 'M120,528 L120,548' },
        { from: 'BoardPresenter', to: 'MovingBelt', core: true, d: 'M246,528 L246,548' },
        { from: 'BoardPresenter', to: 'DepartureCalls', core: true, d: 'M366,528 L366,548' },
        { from: 'HudPresenter', to: 'HudView', core: true, d: 'M548,528 L548,548' },
        { from: 'HudPresenter', to: 'TapGuide', core: true, d: 'M463,528 L463,648 L472,648' },
        { from: 'Feedback', to: 'TapSplash', core: true, d: 'M882,528 L882,548' },
        { from: 'WorkshopRoom', to: 'GuardView', core: true, d: 'M1044,582 L1054,582' },
        { from: 'LevelStudio', to: 'GameSession', core: true, dashed: true, label: 'isolated test copy', lx: 300, ly: 714, d: 'M146,800 L146,714 L446,714 L446,314 L586,314 L586,262' },
        { from: 'LevelStudio', to: 'PuzzleGenerator', core: true, dashed: true, d: 'M446,714 L1166,714 L1166,135 L994,135' },
        { from: 'Workshop', to: 'InterfaceFactory', core: true, dashed: true, d: 'M704,841 L723,841' },
        { from: 'SilhouetteBaker', to: 'Workshop', core: true, dashed: true, d: 'M1054,882 L1054,894 L600,894 L600,882' },

        // Additional verified dependencies (shown in All Connections & Spotlight)
        { from: 'GameBootstrap', to: 'GameBootstrapTools', d: 'M122,178 L122,194' },
        { from: 'GameBootstrap', to: 'GameBootstrapGarland', d: 'M294,178 L294,194' },
        { from: 'GameBootstrap', to: 'WorkshopRoom', d: 'M374,230 L402,230 L402,366 L993,366 L993,548' },
        { from: 'GameBootstrap', to: 'LevelAsset', d: 'M374,90 L893,90 L893,178' },
        { from: 'GameBootstrap', to: 'PortraitFrame', d: 'M260,262 L260,368 L731,368 L731,626' },
        { from: 'GameBootstrap', to: 'HudView', d: 'M316,262 L316,352 L560,352 L560,548' },
        { from: 'GameBootstrap', to: 'DevelopmentHud', d: 'M316,352 L707,352 L707,548' },
        { from: 'GameBootstrapTools', to: 'PowerUpCatalog', d: 'M202,262 L202,296 L896,296' },
        { from: 'GameBootstrapTools', to: 'PowerUpDefinition', d: 'M202,296 L1017,296' },
        { from: 'GameBootstrapTools', to: 'PowerUps', d: 'M202,208 L408,208 L408,142 L644,142' },
        { from: 'GameBootstrapGarland', to: 'GarlandButton', d: 'M374,258 L412,258 L412,664 L569,664' },
        { from: 'GameBootstrapGarland', to: 'PowerUpDefinition', d: 'M374,244 L408,244 L408,302 L1017,302 L1017,296' },
        { from: 'GameBootstrapGarland', to: 'Feedback', d: 'M374,218 L404,218 L404,334 L950,334 L950,462' },
        { from: 'GameSession', to: 'PowerUps', d: 'M634,142 L644,142' },
        { from: 'GameState', to: 'Definitions', d: 'M590,228 L600,228' },
        { from: 'GameState', to: 'Species', d: 'M590,262 L590,276 L744,276 L744,262' },
        { from: 'Definitions', to: 'Species', d: 'M704,228 L714,228' },
        { from: 'PowerUps', to: 'GameState', d: 'M680,178 L680,188 L556,188 L556,194' },
        { from: 'PuzzleGenerator', to: 'LevelAsset', d: 'M893,166 L893,178' },
        { from: 'PuzzleGenerator', to: 'GameSession', d: 'M842,126 L788,126 L788,98 L538,98 L538,106' },
        { from: 'PuzzleGenerator', to: 'Definitions', d: 'M842,148 L798,148 L798,274 L652,274 L652,262' },
        { from: 'RouteBuilder', to: 'BoardLayout', d: 'M1050,166 L1050,172 L1003,172 L1003,178' },
        { from: 'LevelAsset', to: 'BoardLayout', d: 'M944,206 L952,206' },
        { from: 'LevelAsset', to: 'Definitions', d: 'M842,206 L806,206 L806,278 L652,278 L652,262' },
        { from: 'LevelChecks', to: 'Campaign', d: 'M1121,234 L1121,246' },
        { from: 'LevelChecks', to: 'LevelAsset', d: 'M1062,188 L944,188' },
        { from: 'LevelChecks', to: 'BoardLayout', d: 'M1062,206 L1054,206' },
        { from: 'LevelChecks', to: 'Definitions', d: 'M1062,226 L802,226 L802,282 L652,282 L652,262' },
        { from: 'LevelChecks', to: 'GameSession', d: 'M1158,194 L1166,194 L1166,76 L538,76 L538,106' },
        { from: 'Campaign', to: 'LevelAsset', d: 'M1084,272 L1076,272 L1076,240 L893,240 L893,234' },
        { from: 'PowerUpCatalog', to: 'PowerUpDefinition', d: 'M950,271 L958,271' },
        { from: 'PowerUpCatalog', to: 'PowerUps', d: 'M842,262 L812,262 L812,162 L774,162' },
        { from: 'PowerUpDefinition', to: 'PowerUps', d: 'M1017,246 L1017,238 L814,238 L814,154 L774,154' },
        { from: 'BoardPresenter', to: 'Feedback', d: 'M420,486 L432,486 L432,442 L910,442 L910,462' },
        { from: 'BoardPresenter', to: 'BoardLayout', d: 'M340,462 L340,342 L1003,342 L1003,234' },
        { from: 'BoardPresenter', to: 'GameState', d: 'M240,462 L240,330 L516,330 L516,262' },
        { from: 'PackingView', to: 'Feedback', d: 'M120,616 L120,670 L848,670 L848,528' },
        { from: 'PackingView', to: 'GameState', d: 'M156,548 L156,536 L440,536 L440,336 L516,336 L516,262' },
        { from: 'MovingBelt', to: 'BoardLayout', d: 'M246,616 L246,668 L1164,668 L1164,206 L1054,206' },
        { from: 'DepartureCalls', to: 'GameState', d: 'M396,548 L396,336 L516,336 L516,262' },
        { from: 'HudPresenter', to: 'BoardPresenter', d: 'M472,495 L420,495' },
        { from: 'HudPresenter', to: 'GameState', d: 'M626,462 L626,336 L516,336 L516,262' },
        { from: 'HudView', to: 'DevelopmentHud', d: 'M624,582 L634,582' },
        { from: 'HudView', to: 'PortraitFrame', d: 'M624,608 L624,618 L731,618 L731,626' },
        { from: 'DevelopmentHud', to: 'HudView', d: 'M634,568 L624,568' },
        { from: 'Feedback', to: 'HudView', d: 'M832,495 L796,495 L796,568 L624,568' },
        { from: 'Feedback', to: 'Species', d: 'M986,462 L986,328 L744,328 L744,262' },
        { from: 'WorkshopRoom', to: 'BoardPresenter', d: 'M993,548 L993,438 L420,438 L420,476' },
        { from: 'WorkshopRoom', to: 'PortraitFrame', d: 'M942,608 L942,648 L780,648' },
        { from: 'GuardView', to: 'BoardPresenter', d: 'M1097,548 L1097,432 L420,432 L420,472' },
        { from: 'GuardView', to: 'PortraitFrame', d: 'M1097,616 L1097,656 L780,656' },
        { from: 'LevelStudio', to: 'LevelChecks', d: 'M180,800 L180,716 L1158,716 L1158,234' },
        { from: 'LevelStudio', to: 'RouteBuilder', d: 'M210,800 L210,726 L1168,726 L1168,136 L1158,136' },
        { from: 'LevelStudio', to: 'LevelAsset', d: 'M164,800 L164,712 L893,712 L893,234' },
        { from: 'LevelStudio', to: 'Inspectors', d: 'M250,841 L269,841' },
        { from: 'Inspectors', to: 'LevelChecks', d: 'M373,800 L373,716 L1158,716 L1158,234' },
        { from: 'Inspectors', to: 'Workshop', d: 'M477,841 L496,841' },
        { from: 'Workshop', to: 'GameBootstrap', d: 'M560,800 L560,728 L12,728 L12,142 L42,142' },
        { from: 'Workshop', to: 'RouteBuilder', d: 'M620,800 L620,730 L1172,730 L1172,136 L1158,136' },
        { from: 'InterfaceFactory', to: 'HudView', d: 'M827,800 L827,706 L548,706 L548,616' }
    ];

    // 6-step guided tour: "Follow a Tap"
    const TOUR = [
        {
            title: 'Step 1 of 6 · You tap a box on screen',
            text: 'GameBootstrap.Update() catches your finger or mouse tap. HUD buttons get first refusal; if you didn\'t tap a button, BoardPresenter.Pick() fires a ray to find which box you tapped.',
            nodes: ['GameBootstrap', 'BoardPresenter', 'HudView'],
            edges: [['GameBootstrap', 'BoardPresenter'], ['GameBootstrap', 'HudView']]
        },
        {
            title: 'Step 2 of 6 · The Boss asks the Referee',
            text: 'GameBootstrap calls GameSession.TryRelease(boxId). GameSession checks GameState.Evaluate() — the exact same check that draws the white outline! If allowed, it reserves belt space immediately.',
            nodes: ['GameBootstrap', 'GameSession', 'GameState'],
            edges: [['GameBootstrap', 'GameSession'], ['GameSession', 'GameState']]
        },
        {
            title: 'Step 3 of 6 · The Referee drops off receipts',
            text: 'GameSession adds a ReleaseAccepted event. Every 180 ms, Advance() moves every toy clockwise by 1 slot and emits ToyEnteredBelt, ToyCollected, BoxCompleted, or LevelWon / LevelLost.',
            nodes: ['GameSession', 'GameState', 'Definitions'],
            edges: [['GameSession', 'GameState'], ['GameSession', 'Definitions']]
        },
        {
            title: 'Step 4 of 6 · Stage Manager animates the 3D plushies',
            text: 'GameBootstrap.Deliver() drains those events and hands each one to BoardPresenter.Apply(). PackingView jumps toys onto the belt or wraps a sealed box; DepartureCalls marks one animal chirp per group.',
            nodes: ['GameBootstrap', 'BoardPresenter', 'PackingView', 'DepartureCalls'],
            edges: [['GameBootstrap', 'BoardPresenter'], ['BoardPresenter', 'PackingView'], ['BoardPresenter', 'DepartureCalls']]
        },
        {
            title: 'Step 5 of 6 · HUD & Sound react',
            text: 'HudPresenter.Refresh() updates the meter ("3/8"), colors, warnings, and tutorial glove. Feedback plays the animal call, landing puffs, camera shake, and haptics.',
            nodes: ['GameBootstrap', 'HudPresenter', 'HudView', 'TapGuide', 'Feedback', 'TapSplash'],
            edges: [['GameBootstrap', 'HudPresenter'], ['HudPresenter', 'HudView'], ['HudPresenter', 'TapGuide'], ['GameBootstrap', 'Feedback'], ['Feedback', 'TapSplash']]
        },
        {
            title: 'Step 6 of 6 · Smooth motion between ticks',
            text: 'On every single frame (even between 180 ms ticks!), BoardPresenter.Draw() reads GameState.Fraction so MovingBelt slats and riding plushies glide together without ever drifting apart.',
            nodes: ['GameBootstrap', 'GameState', 'BoardPresenter', 'MovingBelt'],
            edges: [['GameBootstrap', 'BoardPresenter'], ['BoardPresenter', 'GameState'], ['BoardPresenter', 'MovingBelt']]
        }
    ];

    // Defs (arrowheads + drop shadow)
    const defs = el('defs', {}, svg);
    const makeArrow = (id, color) => {
        const m = el('marker', { id, viewBox: '0 0 10 10', refX: '8.5', refY: '5', markerWidth: '6.5', markerHeight: '6.5', orient: 'auto-start-reverse' }, defs);
        el('path', { d: 'M0,1.2 L9,5 L0,8.8 Z', fill: color }, m);
    };
    makeArrow('arr-dark', '#1b1714');
    makeArrow('arr-in', '#1b7a72');
    makeArrow('arr-out', '#b86f00');
    makeArrow('arr-red', '#bc321e');
    makeArrow('arr-dash', '#6c5880');

    // Top tiny subtitle bar
    el('text', { x: 24, y: 18, 'font-size': 12, 'font-weight': 700, fill: '#5b4638', 'letter-spacing': '0.06em' }, svg).textContent =
        'DATA FLOW:   LEVEL DATA  →  BOSS (DIRECTOR)  →  BRAIN (PURE C# RULES)  →  SCREEN, SOUND & MOTION';

    // Layer 1: Zone containers
    const zoneLayer = el('g', { id: 'arch-zones' }, svg);
    for (const z of ZONES) {
        const st = ZONE_STYLE[z.id];
        el('rect', {
            x: z.x, y: z.y, width: z.w, height: z.h, rx: 10,
            fill: st.fill, stroke: st.stroke, 'stroke-width': 2.2,
            ...(st.dash ? { 'stroke-dasharray': st.dash } : {})
        }, zoneLayer);
        el('text', { x: z.x + 16, y: z.y + 23, 'font-size': 13.5, 'font-weight': 800, fill: st.title, 'letter-spacing': '0.04em' }, zoneLayer).textContent = z.title;
        el('text', { x: z.x + 16, y: z.y + 40, 'font-size': 11.5, fill: '#5c4b3f' }, zoneLayer).textContent = z.sub;
    }

    // Sub-lanes inside Zone 4
    for (const lane of LANES) {
        el('rect', { x: lane.x, y: lane.y, width: lane.w, height: lane.h, rx: 8, fill: '#fffaf0', stroke: '#4d3a6344', 'stroke-width': 1.4 }, zoneLayer);
        el('text', { x: lane.x + 14, y: lane.y + 21, 'font-size': 12, 'font-weight': 700, fill: '#3f2e52' }, zoneLayer).textContent = lane.title;
    }

    // Partial-class grouping brackets (helps beginners instantly see 1 class = multiple files!)
    el('path', { d: 'M122,178 L122,188 L294,188 L294,178', fill: 'none', stroke: '#bc321e', 'stroke-width': 1.6, 'stroke-dasharray': '3 3' }, zoneLayer);
    el('text', { x: 208, y: 282, 'text-anchor': 'middle', 'font-size': 11, fill: '#7c2b1e', 'font-weight': 600 }, zoneLayer).textContent =
        'GameBootstrap also includes Flow, Art and Settings';
    el('text', { x: 608, y: 282, 'text-anchor': 'middle', 'font-size': 11, fill: '#6e4900', 'font-weight': 600 }, zoneLayer).textContent =
        'GameSession.cs + PowerUps.cs = ONE class · No Unity allowed';
    el('text', { x: 1000, y: 306, 'text-anchor': 'middle', 'font-size': 10.5, fill: '#135953' }, zoneLayer).textContent =
        'Saved in Assets/_PlushParade/ (Data, PowerUps)';
    el('text', { x: 240, y: 658, 'text-anchor': 'middle', 'font-size': 10.5, fill: '#4d3a63' }, zoneLayer).textContent =
        'Outer outlines baked by SilhouetteBaker → Silhouette.shader';
    el('text', { x: 986, y: 658, 'text-anchor': 'middle', 'font-size': 10.5, fill: '#4d3a63' }, zoneLayer).textContent =
        'iOS haptics → Assets/Plugins/iOS/PlushImpact.mm';

    // Helpful highway labels between zones
    const hw = el('g', { 'font-size': 10.5, 'font-weight': 700, fill: '#5b4638' }, zoneLayer);
    el('text', { x: 600, y: 735, 'text-anchor': 'middle', fill: '#5f4b70' }, hw).textContent =
        '▲  Editor tools reuse Core rules & Level Builders — never included in player builds  ▲';

    // Bottom SVG legend strip
    const leg = el('g', { transform: 'translate(24,920)', 'font-size': 11.5, fill: '#3f332b' }, zoneLayer);
    const items = [
        [0, '★  Main hub script', '#bc321e'],
        [152, '●  SCENE = lives in Parade.unity', '#bc321e'],
        [374, 'Gold border = Pure C# (no Unity)', '#a67100'],
        [606, 'Dashed = Editor-only (not shipped)', '#6c5880'],
        [846, 'Click any script box to inspect it!', '#1b7a72']
    ];
    for (const [lx, txt, col] of items) {
        el('rect', { x: lx, y: 0, width: 10, height: 10, rx: 2, fill: col }, leg);
        el('text', { x: lx + 16, y: 9.5, 'font-weight': 600 }, leg).textContent = txt;
    }

    // Layer 2: Edges (drawn under nodes)
    const edgeLayer = el('g', { id: 'arch-edges' }, svg);
    const labelLayer = el('g', { id: 'arch-edge-labels' }, svg);
    const edgeEls = [];
    const labelEls = [];

    for (const e of EDGES) {
        const path = el('path', {
            d: e.d,
            class: 'arch-edge',
            stroke: e.dashed ? '#6c5880' : '#3a2f28',
            'stroke-width': e.core ? 2.1 : 1.4,
            opacity: e.core ? 0.72 : 0.35,
            ...(e.dashed ? { 'stroke-dasharray': '6 4' } : {}),
            'marker-end': e.dashed ? 'url(#arr-dash)' : 'url(#arr-dark)'
        }, edgeLayer);
        edgeEls.push({ e, path });

        if (e.label) {
            const g = el('g', { class: 'arch-edge-label' }, labelLayer);
            const w = e.label.length * 5.7 + 10;
            el('rect', { x: e.lx - w / 2, y: e.ly - 9, width: w, height: 17, rx: 4, fill: '#fbf5e4', stroke: '#1b171455', 'stroke-width': 1 }, g);
            el('text', { x: e.lx, y: e.ly + 2.8, 'text-anchor': 'middle', 'font-size': 9.6, 'font-weight': 700, fill: '#35271f' }, g).textContent = e.label;
            labelEls.push({ e, g });
        }
    }

    // Layer 3: Nodes
    const nodeLayer = el('g', { id: 'arch-nodes' }, svg);
    const nodeEls = {};
    for (const n of NODES) {
        const g = el('g', {
            class: 'arch-node',
            tabindex: '0',
            role: 'button',
            'aria-label': `${n.file}: ${n.sub}`,
            'data-id': n.id
        }, nodeLayer);
        const stroke = n.star ? '#bc321e' : n.zone === 'core' ? '#a67100' : n.zone === 'data' ? '#1b7a72' : n.zone === 'editor' ? '#6c5880' : '#3d3048';
        const fill = n.star ? '#fff2d8' : '#fffdf7';
        el('rect', {
            x: n.x, y: n.y, width: n.w, height: n.h, rx: 6,
            class: 'card-bg',
            fill, stroke, 'stroke-width': n.star ? 2.5 : 1.7,
            ...(n.partial ? { 'stroke-dasharray': '5 3' } : {})
        }, g);

        const isScene = n.scene && n.scene.startsWith('Parade.unity');
        if (isScene) {
            el('rect', { x: n.x + n.w - 47, y: n.y + 5, width: 42, height: 14, rx: 2, fill: '#bc321e' }, g);
            el('text', { x: n.x + n.w - 26, y: n.y + 15, 'text-anchor': 'middle', 'font-size': 8.5, 'font-weight': 800, fill: '#fffaf0', 'letter-spacing': '0.06em' }, g).textContent = 'SCENE';
        }

        const narrow = n.w < 92;
        const textY = n.h >= 66 ? n.y + 29 : n.h >= 56 ? n.y + 24 : n.y + 20;
        const fitFont = Math.floor(((n.w - 14) / Math.max(1, n.label.length * 0.57)) * 10) / 10;
        const fontSize = n.star ? 14 : Math.min(12.2, Math.max(9.6, fitFont));
        el('text', {
            x: n.x + n.w / 2, y: textY,
            'text-anchor': 'middle', 'font-size': fontSize, 'font-weight': 700,
            'font-family': 'Consolas, monospace', fill: '#1b1714'
        }, g).textContent = n.label;

        const subY = n.h >= 66 ? n.y + 49 : n.h >= 56 ? n.y + 41 : n.y + 35;
        el('text', {
            x: n.x + n.w / 2, y: subY,
            'text-anchor': 'middle', 'font-size': narrow ? 9.2 : n.star ? 11.2 : 10.2,
            fill: '#5b4638'
        }, g).textContent = n.sub;

        g.addEventListener('click', () => selectNode(n.id));
        g.addEventListener('keydown', ev => {
            if (ev.key === 'Enter' || ev.key === ' ') { ev.preventDefault(); selectNode(n.id); }
        });
        nodeEls[n.id] = g;
    }

    // State
    let mode = 'big'; // 'big' | 'all' | 'tour'
    let selected = 'GameBootstrap';
    let tourStep = 0;

    function applyVisuals() {
        const showAll = mode === 'all';
        const tour = mode === 'tour' ? TOUR[tourStep] : null;
        tourBar.hidden = !tour;

        // Connected sets for spotlight mode
        const incoming = new Set(), outgoing = new Set();
        if (!tour && selected) {
            for (const e of EDGES) {
                if (e.to === selected) incoming.add(e.from);
                if (e.from === selected) outgoing.add(e.to);
            }
        }

        for (const n of NODES) {
            const g = nodeEls[n.id];
            g.classList.remove('is-selected', 'is-in', 'is-out', 'is-dim', 'is-tour');
            if (tour) {
                if (tour.nodes.includes(n.id)) g.classList.add('is-tour');
                else g.classList.add('is-dim');
            } else if (selected) {
                if (n.id === selected) g.classList.add('is-selected');
                else if (incoming.has(n.id)) g.classList.add('is-in');
                else if (outgoing.has(n.id)) g.classList.add('is-out');
                else g.classList.add('is-dim');
            }
        }

        const isTourEdge = e => tour && tour.edges.some(([a, b]) => a === e.from && b === e.to);
        for (const { e, path } of edgeEls) {
            path.classList.remove('is-dim', 'is-active', 'is-in', 'is-out', 'is-tour');
            path.setAttribute('marker-end', e.dashed ? 'url(#arr-dash)' : 'url(#arr-dark)');
            if (tour) {
                if (isTourEdge(e)) {
                    path.style.display = '';
                    path.classList.add('is-tour');
                    path.setAttribute('marker-end', 'url(#arr-red)');
                } else {
                    path.style.display = e.core ? '' : 'none';
                    path.classList.add('is-dim');
                }
            } else if (selected) {
                if (e.to === selected) {
                    path.style.display = '';
                    path.classList.add('is-in');
                    path.setAttribute('marker-end', 'url(#arr-in)');
                } else if (e.from === selected) {
                    path.style.display = '';
                    path.classList.add('is-out');
                    path.setAttribute('marker-end', 'url(#arr-out)');
                } else {
                    path.style.display = showAll || e.core ? '' : 'none';
                    path.classList.add('is-dim');
                }
            } else {
                path.style.display = showAll || e.core ? '' : 'none';
            }
        }

        for (const { e, g } of labelEls) {
            g.classList.remove('is-dim', 'is-tour');
            if (tour) {
                if (isTourEdge(e)) g.classList.add('is-tour');
                else g.classList.add('is-dim');
            } else if (selected) {
                if (e.from === selected || e.to === selected) g.classList.remove('is-dim');
                else g.classList.add('is-dim');
            }
        }

        renderTourBar();
        renderInspector();
    }

    function renderTourBar() {
        if (mode !== 'tour') return;
        const t = TOUR[tourStep];
        tourBar.querySelector('strong').textContent = t.title;
        tourBar.querySelector('span').textContent = t.text;
        const dots = tourBar.querySelector('.arch-dots');
        dots.replaceChildren();
        TOUR.forEach((_, idx) => {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = 'arch-dot';
            b.setAttribute('aria-label', `Go to step ${idx + 1}`);
            b.setAttribute('aria-pressed', String(idx === tourStep));
            b.onclick = () => { tourStep = idx; applyVisuals(); };
            dots.appendChild(b);
        });
    }

    function chips(ids, cls, emptyText) {
        const wrap = document.createElement('div');
        wrap.className = 'arch-chips';
        if (!ids.length) {
            const span = document.createElement('span');
            span.className = 'arch-none';
            span.textContent = emptyText;
            wrap.appendChild(span);
            return wrap;
        }
        for (const id of ids) {
            const b = document.createElement('button');
            b.type = 'button';
            b.className = `arch-chip ${cls}`;
            b.textContent = byId[id].file;
            b.onclick = () => {
                if (mode === 'tour') mode = 'big';
                selected = id;
                syncModeButtons();
                applyVisuals();
            };
            wrap.appendChild(b);
        }
        return wrap;
    }

    function renderInspector() {
        const id = mode === 'tour' ? TOUR[tourStep].nodes[0] : (selected || 'GameBootstrap');
        const n = byId[id];
        if (!n) return;

        const usedBy = [...new Set(EDGES.filter(e => e.to === id).map(e => e.from))];
        const uses = [...new Set(EDGES.filter(e => e.from === id).map(e => e.to))];

        inspector.replaceChildren();

        const head = document.createElement('div');
        head.className = 'arch-inspector-head';
        const h4 = document.createElement('h4');
        h4.textContent = n.file;
        head.appendChild(h4);

        const asmBadge = document.createElement('span');
        asmBadge.className = `arch-badge ${n.asm.toLowerCase()}`;
        asmBadge.textContent = `PlushParade.${n.asm}`;
        head.appendChild(asmBadge);

        if (n.scene.startsWith('Parade.unity')) {
            const sc = document.createElement('span');
            sc.className = 'arch-badge scene';
            sc.textContent = n.scene;
            head.appendChild(sc);
        }

        const link = document.createElement('a');
        link.className = 'arch-source';
        link.href = n.path;
        link.textContent = 'Open source file ↗';
        head.appendChild(link);
        inspector.appendChild(head);

        // Left column: Plain-English job + 13-year-old analogy
        const left = document.createElement('div');
        const job = document.createElement('p');
        job.textContent = n.job;
        left.appendChild(job);
        const analogy = document.createElement('div');
        analogy.className = 'arch-analogy';
        const ab = document.createElement('b');
        ab.textContent = 'Think of it like…';
        analogy.appendChild(ab);
        analogy.appendChild(document.createTextNode(n.analogy));
        left.appendChild(analogy);
        inspector.appendChild(left);

        // Right column: Metadata + clickable connection chips
        const right = document.createElement('div');
        right.className = 'arch-meta-list';

        const whereLabel = document.createElement('span');
        whereLabel.className = 'arch-meta-label';
        whereLabel.textContent = `Where it lives · Key pieces`;
        right.appendChild(whereLabel);
        const whereText = document.createElement('p');
        whereText.style.margin = '0 0 10px';
        whereText.style.fontSize = '13.5px';
        whereText.textContent = `${n.scene}  ·  ${n.methods.join(', ')}`;
        right.appendChild(whereText);

        const inLabel = document.createElement('span');
        inLabel.className = 'arch-meta-label';
        inLabel.textContent = `Used by (${usedBy.length})`;
        right.appendChild(inLabel);
        right.appendChild(chips(usedBy, 'in', 'Top-level entry point (no script calls it directly)'));

        const outLabel = document.createElement('span');
        outLabel.className = 'arch-meta-label mt';
        outLabel.textContent = `Talks to (${uses.length})`;
        right.appendChild(outLabel);
        right.appendChild(chips(uses, 'out', 'Leaf script (depends only on Unity or C#)'));

        inspector.appendChild(right);
    }

    function syncModeButtons() {
        document.querySelectorAll('.arch-modes button[data-mode]').forEach(btn => {
            btn.setAttribute('aria-pressed', String(btn.dataset.mode === mode));
        });
    }

    function selectNode(id) {
        if (mode === 'tour') {
            mode = 'big';
            syncModeButtons();
        }
        selected = selected === id ? null : id;
        applyVisuals();
    }

    document.querySelectorAll('.arch-modes button[data-mode]').forEach(btn => {
        btn.addEventListener('click', () => {
            mode = btn.dataset.mode;
            if (mode === 'tour') { tourStep = 0; }
            syncModeButtons();
            applyVisuals();
        });
    });

    const resetBtn = document.getElementById('arch-reset');
    if (resetBtn) {
        resetBtn.addEventListener('click', () => {
            mode = 'big';
            selected = null;
            syncModeButtons();
            applyVisuals();
        });
    }

    tourBar.querySelector('[data-step="prev"]').addEventListener('click', () => {
        tourStep = (tourStep - 1 + TOUR.length) % TOUR.length;
        applyVisuals();
    });
    tourBar.querySelector('[data-step="next"]').addEventListener('click', () => {
        tourStep = (tourStep + 1) % TOUR.length;
        applyVisuals();
    });

    // Start on Big Picture with NOTHING dimmed so the very first glance shows ALL 35 scripts cleanly!
    selected = null;
    syncModeButtons();
    applyVisuals();
})();
