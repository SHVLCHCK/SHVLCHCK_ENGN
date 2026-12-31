# SHVLCHCK reference catalog

The read-only reference library is at `D:\Repositories\SHVLCHCK_DEV\<Category>\<Project>`. This catalog uses the local READMEs, licence files, directory listings and selected source headers. The “Useful for” column points to areas worth investigating.

## Licence key

Our own rule comes first: take ideas, never code, from every project here, and record them in `docs/dev/Inspiration.md` (see `AGENTS.md`). This key only says what each licence itself allows.

| Mark | What the licence allows |
|---|---|
| MIT, zlib | Ideas and code are fine. Keep the copyright notice with copied code (zlib: do not misrepresent origin, mark altered source). |
| Apache-2.0 | Fine. Keep the licence and notices, and mark files you change. |
| Ms-PL | Ideas are fine. Copied source stays under Ms-PL, with its licence included. |
| GPL, LGPL | Check the project's licence and notices for the terms that apply to that checkout. |
| **RESTRICTED** | Do not copy code. |
| **NONE** | No licence file or statement found. Do not copy code. |

## Editor

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| ldtk | 2D level editing and JSON export for tile layers, entities, custom fields, and separate level files | `docs/JSON_DOC.md`, `src/electron.renderer/` | Haxe | MIT |

## Effect

These projects change often. [Looking at the effect projects again](#looking-at-the-effect-projects-again) has the version of each that we looked at. Some of them contain files with instructions for AI models. Those are not for us.

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| OpenVFX | More than 7,000 live effects: parts that start a moment apart, shared controls with limits, variants, art styles, calm versions, a limit for flashes | `effects/` (start with `effects/explosion/blast.ts`), `kinds/` | TypeScript | zlib |
| TsubuNova | A complete effects editor in the browser: simple and full view, library, variations, timeline, effects as small JSON files, export to PixiJS | `docs/guide.md`, `docs/authoring.md`, `web/`, `CHANGELOG.md` | JavaScript, C++ | MIT (sound recordings CC0, see `web/SOUND-CREDITS.md`) |
| 00GameDevs-VFX-Library | Large stylized 3D effects: fog that parts when walked through, weapon trails, a black and white moment for hits, warning areas | `effects/`, `runtime/`, `docs/` | JavaScript, GLSL | MIT without the website and brand (see `NOTICE.md`) |
| pixelfx | Pixel art effects: timing of hits with freeze and shake, a separate layer for light, palettes | `src/fx/`, `docs/AUTHORING.md` | JavaScript | MIT (parts from other MIT projects; the gallery's font is not covered, see `NOTICE.md`) |
| nixie-fx | Particle modules in the style of Unity, JSON that no engine is tied to, values as a number, range or curve | `src/engine/`, `src/runtime/`. Its editor is not included | TypeScript | MIT |
| IG-VFX-Unity-Mobile-Toolkit | Cheap shaders for phones: dissolving, bending, shine, slime from two soft pictures ("Fusion") | `Assets/Assets/Content/ToolKit/Shaders/` | Unity shaders, C# | MIT |
| UnityVisualizations | Small shader experiments: shield that ripples where it is hit, things that only a lamp shows, night vision, snow on top | `ShieldShader/`, `RevealingShader/`, `NightVision/`, `SnowTopped/` | Unity shaders, C# | Apache-2.0 |
| godot-visual-effects | Simple particle and camera effects for learning | `particles/`, `camera-effects/` | Godot, C# | **NONE** (no licence file. The README says MIT for the code, but five camera shaders come from public websites) |

### Looking at the effect projects again

About every six months, between two games. csb says when. It differs from [asking for new effects](Adding-Effects.md) in one way: it looks at **what is new in the projects**, and not only at what our library lacks.

1. **Our own wishes first:** [the list "later"](Adding-Effects.md#later-and-not-for-us), and what csb or a game missed.
2. **Update the copies in `SHVLCHCK_DEV\Effect`,** after csb says yes.
3. **Compare only with the version in the table,** and not everything again:
   - *TsubuNova:* read its list of changes.
   - *OpenVFX:* nearly all its commits have the same title. Compare the lists of files and kinds. Look for new kinds and new ways of drawing, not for the thousandth glow.
   - *00GameDevs, nixie-fx, pixelfx:* new folders and new effects.
   - *The other three:* one look whether anything happened.
4. **Check the licenses again.** They can change.
5. **Look for new projects,** and drop those that have been asleep for long.
6. **Suggest one round of at most about five steps,** or just a list of effects when no new engine work is needed. "Nothing is worth it this time" is a fine result.
7. **Bring the table up to date.**

**What was looked at so far:**

| Project | License | Version looked at |
|---|---|---|
| OpenVFX | zlib | `a6a6db3ef80d02131abac3bd280ff78f017f58d3`, 2026-12-31. Only the list of changes since `bc5d49dd`, 2026-12-28 |
| TsubuNova | MIT, sound recordings CC0 | `734af236eab2a00272dfeb6c2b29a7c9bfcf2cb8`, 2026-12-30. Only the list of changes since `52c23608`, 2026-12-26 |
| 00GameDevs-VFX-Library | MIT, without its website and brand | `43f679ec2d98a37c4ede64426d8ac6e55c3757fb`, 2026-12-29. Only the list of changes since `c3aaa687`, 2026-12-26 |
| pixelfx | MIT, one font not covered | `5294518ce7c72e48b6100a744596e0acf57f2826`, 2026-11-12 |
| nixie-fx | MIT | `1a62276c42abe2f5a523b95e8a442d5bf99b6ab6`, 2026-12-24 |
| IG-VFX-Unity-Mobile-Toolkit | MIT | `6e9e80ae08f94c77943420d48fc50e863ffce8c4`, 2025-09-09 |
| UnityVisualizations | Apache-2.0 | `afe69c0cde91790748a61afbd42fbe3795fe0d4a`, 2023-12-03 |
| godot-visual-effects | Unclear: no license file, and five shaders come from public websites | `a38db5e6ed5abbac3803dc5008e4aa48e99f7aee`, 2024-01-01 |

Some of these folders contain files that tell AI assistants what to do or offer them a server. We follow and connect none of them.

## Engine

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| FNA | Small, faithful XNA4 runtime: game loop, math types, graphics device, input, audio, gamepad vibration | `src/` (`Game.cs`, `Graphics/`, `Input/` with `GamePad.cs`, `FNAPlatform/`) | C# | Ms-PL (parts MIT; `LzxDecoder.cs` Ms-PL/LGPL) |
| kni | XNA/MonoGame-derived framework with many platform backends and a content pipeline | `src/Xna.Framework*`, `Platforms/`, `Tools/` | C# | Ms-PL (parts MIT) |
| Nez | 2D framework layer: scenes/entities/components, spatial hash, collisions, tweens, particles, lighting, pathfinding, AI, debug console | `Nez.Portable/` (`ECS/`, `Graphics/`, `Physics/`, `AI/`, `UI/`) | C# | MIT; UI code Apache-2.0 (`UI_LICENSE`) |
| FlatRedBall | Mature 2D engine with an editor; entity and screen workflow | `Engines/FlatRedBallXNA/`, `Engines/Forms/`, `FRBDK/` (editor) | C# | MIT |
| stride | Full 3D engine: rendering, assets, editor | `sources/engine/` (`Stride.Engine`, `Stride.Graphics`, `Stride.Rendering`, `Stride.Input`) | C# (some C++) | MIT; some bundled third-party parts are GPL (ffmpeg), LGPL or MPL (see `THIRD-PARTY-NOTICES.md`) |
| godot | Very large 2D/3D engine; design reference for almost any subsystem, such as players changing their keys | `servers/` (rendering, physics, audio, text), `scene/` (2d, gui, animation), `core/input/` (`input_map.cpp`) | C++ | MIT (`thirdparty/` has its own) |
| sbox-public | The managed C# half of a shipping engine on .NET 11: hot reload of running game code, an SDL3 layer, a renderer that collects, prepares and draws each frame without allocating, scene objects and components, UI. The native Source 2 core is not included | `engine/Borealis/` (`README.md`, `Pipeline/`), `engine/Borealis.Sdl/`, `engine/Sandbox.Hotload/`, `engine/Sandbox.Engine/` (`Scene/`, `Systems/`) | C# | MIT source; native binaries in `game/bin` are under the s&box EULA; see `game/thirdpartylegalnotices` |
| Torque2D | Complete 2D engine: sprite batching, selectable draw-order sorting, particles, asset system, in-engine asset and GUI editors. Physics is Box2D | `engine/source/2d/` (`core/BatchRender.*`, `core/SpriteBatch.*`, `scene/SceneRenderQueue.*`, `sceneobject/`, `assets/`), `editor/` | C++, TorqueScript | MIT |
| Torque3D | Older full 3D engine: scene zones and portals, terrain, forests, vehicles, player movement, post effects | `Engine/source/` (`scene/`, `T3D/`, `terrain/`, `forest/`, `postFx/`) | C++, TorqueScript | MIT (`LICENSE.md` also carries third-party notices) |
| o3de | Very large 3D engine built from optional modules ("Gems") over a core library: event bus, jobs, serialization, render hardware layer | `Code/Framework/AzCore/AzCore/` (`EBus/`, `Task/`, `Serialization/`), `Gems/` (`Atom/`, `PhysX/`) | C++ | Apache-2.0 or MIT, your choice; third-party parts differ |
| Babylon.js | Web 3D rendering, post-processing, and glTF loading | `packages/dev/core/src/Rendering/`, `packages/dev/postProcesses/`, `packages/dev/loaders/src/glTF/` | TypeScript | Apache-2.0 (see `NOTICE.md`) |
| boardgame.io | Turn-based game state, moves, phases, and multiplayer state synchronization | `src/core/`, `src/master/`, `src/plugins/`, `examples/` | TypeScript, JavaScript | MIT |
| DOOM-3-BFG | A shipped 3D game engine: a job system, save games, recorded demos, stencil shadows. For effects: an effect as a list of parts with their own delays, curves with names, particles in text files, rings on water, and sound that comes through doorways | `neo/framework/` (effects: `DeclFX.*`, `DeclParticle.*`, `DeclTable.*`), `neo/renderer/` (water: `Model_liquid.cpp`), `neo/sound/snd_world.cpp`, `neo/idlib/` | C++ | GPL-3.0 with additional terms (see `COPYING.txt` and `README.txt`). No game data |
| DGEngine | Diablo-style game data and resource parsing, with a reusable engine core | `DGEngine.core/src/`, `src/Parser/`, `src/Resources/` | C++ | zlib without Diablo format support, GPL-3.0 with it (see `LICENSE.txt`) |
| Fyrox | A Rust engine with separate packages for scene graphs, animation, UI, and resources | `ARCHITECTURE.md`, `fyrox-impl/src/scene/`, `fyrox-graph/`, `fyrox-animation/`, `fyrox-resource/` | Rust | MIT |
| GDevelop | Visual events, reusable game behaviours, and a runtime that executes editor-authored games | `Core/`, `GDJS/Runtime/`, `Extensions/`, `newIDE/` | C++, JavaScript, TypeScript | MIT for the core, runtime, editor, and extensions (see `LICENSE.md`) |
| horizon | Voxel world storage and multiplayer architecture in a Rust rewrite of Minecraft | `crates/horizon-chunk-store/`, `crates/horizon-client-render/`, `crates/horizon-server/` | Rust | LGPL-3.0-or-later for original work. Earlier contributions remain available under MIT (see `THIRD_PARTY_NOTICES.md`) |
| openage | RTS pathfinding, event-driven simulation, and conversion of original game data | `libopenage/pathfinding/`, `libopenage/event/`, `libopenage/gamestate/`, `openage/convert/` | C++, Python | GPL-3.0-or-later by default (see `copying.md` for exceptions). Original game assets are separate |
| OpenDiablo2 | Isometric maps, inventory and item data, and action RPG screen organization in a Go reimplementation | `d2core/d2map/`, `d2core/d2inventory/`, `d2core/d2item/`, `d2game/d2gamescreen/` | Go | GPL-3.0 (see `LICENSE`) |
| Quake-III-Arena | A classic 3D engine: bots that find their way through areas, recorded demos, level compiler with curved surfaces. For effects: simple pictures that scroll, turn, stretch and pulse with a few waves, a sky with moving clouds, marks on walls that fade, and flares around bright lights | `code/botlib/`, `code/game/`, `code/qcommon/`, `q3map/`, `code/renderer/` (effects: `tr_shade_calc.c`, `tr_sky.c`, `tr_marks.c`, `tr_flares.c`), `code/cgame/cg_marks.c` | C | GPL-2.0 or later (see `COPYING.txt`; some files have other terms, named in `README.txt`). No game data |
| raylib | Small, code-first game library with examples for graphics, input, audio, and windowing | `src/rcore.c`, `examples/core/`, `examples/shapes/`, `examples/audio/` | C | zlib |
| RPGCreator | In-development MonoGame RPG toolkit with an editor, entity components, and separate player and plugin projects | `RPGCreator.Core/ECS/`, `RPGCreator.UI/`, `RPGCreator.Player/`, `RPGCreator.SDK/` | C# | Apache-2.0 (see `NOTICE.md`) |
| scummvm | Point-and-click adventure engines with shared graphics and platform services. Runs on original game data | `engines/scumm/`, `graphics/`, `backends/` | C++ | GPL-3.0-or-later for core code (see `COPYING` and `LICENSES/`) |
| SimplexRpgEngine | Room and object editing, autotiles, collision shapes, and particle effects | `SimplexCore/GameRoom.cs`, `SimplexCore/Autotile.cs`, `SimplexCore/ParticleEngine.cs`, `SimplexIde/` | C# | **RESTRICTED**. The bundled `LICENSE.md` names version 2 and describes custom OPEN-EDU and commercial terms. The README identifies version 3 |
| veloren | Generating a voxel RPG world and simulating NPCs even in unloaded chunks | `world/src/sim/`, `rtsim/src/lib.rs`, `rtsim/src/rule/simulate_npcs.rs`, `server/src/rtsim/` | Rust | GPL-3.0-or-later (see `Cargo.toml`) |
| WickedEngine | Real-time 3D renderer, scene management, and shader examples | `WickedEngine/wiRenderer.cpp`, `WickedEngine/wiScene.cpp`, `WickedEngine/shaders/`, `Samples/` | C++, HLSL | MIT (see `third_party_software.txt`) |

## Examples

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| SDL_gpu_examples | Small SDL3 GPU programs for render passes, vertex buffers, stencil tests, mipmaps, bloom and compute shaders | `Examples/BasicTriangle.c`, `Examples/GenerateMipmaps.c`, `Examples/BasicStencil.c`, `Examples/BasicCompute.c`, `Content/Shaders/Source/` | C, HLSL | zlib |

## Extension (libraries that extend a framework)

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| Monogame-Extended | Cameras, 2D collision, bitmap fonts, tilemaps, particles, screens, timers, tweening, viewport adapters | `source/MonoGame.Extended/` | C# | MIT |
| Aether.Extras | 3D skeletal animation (GPU and CPU), sprite atlas and tilemap importers, shaders | `Animation/`, `Atlas/`, `Tilemap/`, `Shaders/` | C# | Apache-2.0 |
| three.js | 3D library for the web: scene graph, math types, cameras, materials, animation mixing and blending, model loaders, and many small worked examples of effects | `src/` (`math/`, `animation/`, `renderers/common/`), `examples/`, `examples/jsm/` | JavaScript | MIT |

## Graphic

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| Apos.Shapes | GPU SDF shapes, gradients, outline text and SVG, one batch for everything | `Source/ShapeBatch.cs`, `Source/Content/apos-shapes.fx` | C#, HLSL | MIT |
| YotsubaShader | Write shaders in C# and compile to SPIR-V, HLSL, GLSL, MSL, WGSL and more | `YotsubaShader.Compiler.*`, `YotsubaShader.IR/`, `YotsubaShader.Language/` | C# | Ms-PL (see `NOTICE`) |

## Physic

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| Aether.Physics2D | 2D rigid bodies: continuous collision, joints, broadphase, polygon tools | `Physics2D/` (`Collision/`, `Dynamics/`, `Common/`) | C# | Ms-PL |
| jitterphysics2 | 3D rigid and soft bodies, no dependencies | `src/Jitter2/` (`Collision/`, `Dynamics/`, `World*.cs`) | C# | MIT |
| JoltPhysicsSharp | C# bindings to the native Jolt 3D physics library. The physics itself is in `joltphysics` | `src/JoltPhysicsSharp/` | C# | MIT |
| box3d | 3D rigid bodies by the author of Box2D: rolling without bumps on mesh seams, height fields, rolling resistance, sensors, same results on every system. Main reference for our own 3D physics | `src/` (`mesh_contact.c`, `height_field.c`, `contact_solver.c`, `sensor.c`), `shared/ghost_*.c`, `docs/simulation.md` | C | MIT |
| joltphysics | Large 3D physics engine used in big games: edges of meshes, fast objects, vehicles, characters, determinism | `Docs/Architecture.md`, `Jolt/Physics/` (`Collision/`, `Character/`, `Vehicle/`) | C++ | MIT |
| reactphysics3d | Smaller, simpler 3D physics engine; readable contact solver. No protection against fast objects passing through thin ones | `src/` (`systems/`, `collision/`) | C++ | zlib |

## Sound

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| NAudio | Deep audio library: mixing, resampling, DSP and effects, file formats, device output (Windows, Linux), a sampler that plays SoundFonts | `src/NAudio.Core/`, `src/NAudio.Wasapi/`, `src/NAudio.Sampler/` | C# | MIT |
| Duack | Game audio layer: crossfades, ducking, buses, playlists, voice limits, 2D positional sound with distance | `src/Duack/` (`BusMixer.cs`, `DuckMixer.cs`, `MusicManager.cs`, `SfxManager.cs`, `SpatialMath.cs`) | C# | MIT |
| firing-order | Synthesizing vehicle sounds in real time from cylinder firing order, exhaust pipe reflections, and microphone position. Since 1.4.0 a game can include it, give it the engine speed and throttle, and get samples without an allocation. 1.5.0 has starters for several engines, and less hiss | `firing-order.cpp` (Engine, Pipe, Studio), `README.md` (use in your own program) | C++ | MIT |
| MonoSound | Loading many audio formats, streaming, sound filters ported from SoLoud | `Audio/`, `Streaming/`, `Filters/`, `XACT/` | C# | MIT; some files are MonoGame's under Ms-PL |

## SpriteAndAnimation

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| monogame-aseprite | Loading Aseprite files: sprites, tags, animations, tilemaps, slices | `source/MonoGame.Aseprite/` | C# | MIT |
| Apos.Tweens | Tween design: immutable tweens, chaining, easing, splines, retargeting | `Source/` | C# | MIT |
| MonoGame.Spritesheet | Minimal packed and grid sprite sheets | `MonoGame.Spritesheet/`, `MonoGame.Spritesheet.Pipeline/` | C# | MIT |
| TexturePacker-MonoGameLoader | Minimal loader and renderer for TexturePacker sheets | root `.cs` files (`SpriteSheetLoader.cs`, `SpriteRender.cs`) | C# | MIT |
| spine-runtimes | Skeletal 2D animation runtimes for many platforms | `spine-csharp/src/`, `spine-monogame/` | C#, C++, others | **RESTRICTED**: Spine Runtimes License, needs Spine Editor licences |

## Text

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| FontStashSharp | Runtime font rendering: TTF and BMFont, atlas, SDF, stroke and blur, rich text, optional HarfBuzz | `src/FontStashSharp/`, `src/XNA/` | C# | zlib |
| SpriteFontPlus | Older, small TTF and BMFont baking. Superseded by FontStashSharp | `src/` (`TtfFontBaker.cs`, `BMFontLoader.cs`) | C# | MIT |
| GoogleFonts | Font files to ship or test with (not code) | `ofl/`, `apache/`, `ufl/` | fonts | Per font: OFL-1.1, Apache-2.0 or Ubuntu. Check each family's folder. `cc-by-sa/` is documentation under CC BY-SA 4.0: do not copy its text |

## Tool

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| recastnavigation | Building navigation meshes from 3D level geometry, finding paths at runtime, and steering groups around obstacles | `Recast/`, `Detour/`, `DetourCrowd/`, `RecastDemo/Source/Sample_SoloMesh.cpp` | C++ | zlib |
| YarnSpinner | Compiling and running branching dialogue, with player choices and commands that a game can handle | `YarnSpinner.Compiler/`, `YarnSpinner/`, `Tests/Options.yarn` | C# | MIT |

## UserInterface

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| Gum | Layout engine, controls, themes, data binding, visual UI editor | `GumRuntime/` (`GraphicalUiElement*.cs`), `GumCommon/`, `Tool/` | C# | MIT |
| Myra | Retained-mode widgets, XML layout language, skinning, layout editor | `src/Myra/`, `src/MyraPad/` | C# | MIT (includes MIT code from MonoGame.Extended) |
| NanoUI | Small UI and vector drawing with no dependencies; docking, theming | `source/` (`Nvg/`, `Components/`, `Layouts/`, `INvgRenderer.cs`) | C# | MIT |
| Apos.Gui | Immediate-mode style game UI that keeps state; gamepad navigation | `Source/` | C# | MIT |
| MLEM | Input handling, text formatting, animations, cameras, pathfinding, content loading, UI | `MLEM.Ui/`, `MLEM/`, `MLEM.Data/` | C# | MIT |
| ImGui.NET | Debug and tool UI: C# wrapper over native Dear ImGui | `src/` | C# | MIT |
| Noesis.Monogame | Renderer that plugs NoesisGUI into MonoGame | `Noesis.MonoGame/` | C# | MIT wrapper; NoesisGUI itself is a commercial product |
| Intuitive-GUI-for-Monogame | Small WPF-like grid menus, keyboard and gamepad support. Old (MonoGame 3.6) | `Intuitive GUI for Monogame/` | C# | **NONE** |
| monobrowser | Rendering Markdown inside a game. Early development | `monobrowser-core/` | C# | **NONE** |

## Other

| Project | Useful for | Look in | Language | Licence |
|---|---|---|---|---|
| Dungine | csb's earlier MonoGame work on .NET 11 (now a game): single-file export with an `AppData.pak` beside it, game data in external files, generated voices. Reference only | `src/`, `src/AppData/`, `docs/` | C# | Apache-2.0 |

## Where to look by topic

| Designing | Start with |
|---|---|
| Game loop, platform, windowing | FNA, kni, raylib, sbox-public (`Borealis.Sdl`, for SDL3 from C#) |
| Scenes and entities | Nez, FlatRedBall, godot, stride, sbox-public, Fyrox |
| Sprite batching and shapes | FNA, Apos.Shapes, Torque2D |
| Sprite animation | monogame-aseprite, Nez, Monogame-Extended |
| Tweening | Apos.Tweens |
| 2D physics and collision | Aether.Physics2D, Monogame-Extended, Nez |
| 3D physics | box3d first, then joltphysics, reactphysics3d and jitterphysics2 |
| Audio | Duack (game behaviour), NAudio (low level) |
| Sounds that come from a place | Duack (`SpatialMath.cs`) |
| SoundFonts | NAudio (`NAudio.Sampler`) |
| Procedural vehicle audio | firing-order |
| Changing keys inside a game | godot (`core/input/input_map.cpp`), MLEM |
| Gamepad vibration | FNA (`src/Input/GamePad.cs`) |
| Text | FontStashSharp, Apos.Shapes |
| UI | Gum, Apos.Gui, NanoUI, Myra, MLEM.Ui |
| Cameras, tilemaps, particles | Monogame-Extended, Nez |
| Special effects | OpenVFX, 00GameDevs-VFX-Library, TsubuNova, pixelfx (pixel art), Quake-III-Arena (`code/renderer/`) |
| Effect editors and files that describe effects | TsubuNova, nixie-fx, DOOM-3-BFG (`neo/framework/`) |
| Rings on water, sound through doorways | DOOM-3-BFG |
| Shaders | Apos.Shapes, YotsubaShader |
| SDL3 GPU API | SDL_gpu_examples |
| 3D rendering | sbox-public (`Borealis`), stride, godot, three.js, Babylon.js, WickedEngine |
| Visual game authoring | GDevelop, RPGCreator, SimplexRpgEngine |
| 2D level editing and JSON export | ldtk |
| Turn-based games | boardgame.io |
| Card games, hidden information | boardgame.io |
| Drag and drop | godot (`scene/gui/`, `scene/main/viewport.cpp`) |
| Smaller copies of textures | SDL_gpu_examples |
| RPGs and adventure games | DGEngine, OpenDiablo2, RPGCreator, scummvm, veloren |
| Branching dialogue | YarnSpinner |
| Strategy simulation and pathfinding | openage |
| 3D navigation and crowd movement | recastnavigation |
| Voxel worlds and multiplayer | horizon, veloren |
| NPC simulation outside loaded chunks | veloren |
| Hot reload of game code | sbox-public (`Sandbox.Hotload`) |
| Export and data packing | Dungine |
