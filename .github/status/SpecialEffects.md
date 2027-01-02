# SHVLCHCK: Special effects

At 27.1.1.15 (`0c8bbfac`) [the library](../../editors/SFXEDTR/src/data/effects) has 326 effects in 86 groups. Of these, 249 are visible and 77 are sound effects, including five rooms and four filters. See the [AI guide](../../docs/man/AI-Guide.md) for recipe names and the [editor manual](../../editors/SFXEDTR/docs/man/README.md) to try them. The cost is what the heaviest effect of a group had in the air at once, and how much of the view it painted, as the editor shows it under the view. A group with no particles costs little: its parts are shapes, words and changes to a figure. A look of the whole picture costs one or more passes over all of it, so use few at once.

In [Cards with powers](../../games/Spaces/src/data/cards/cards-with-powers/placeholder_match-effects.json), look at `damageStopped`. Its `shows` puts a ring on the card and its `plays` calls for the hit sound. [CardMatchViews](../../docs/man/AI-Guide.md#show-a-match-with-effects) plays them together when that event reaches the screen.

Try [Effects in Common Ground](../../games/Spaces/src/Effects/README.md). The game loads its own [copies](../../games/Spaces/src/data/effects). Its player asks for sounds and the game passes those requests to `EffectSounds.Play`. To copy a recipe into another game, use [effects](../../docs/man/Command-Line.md#effects).

| Group (effects) | For | Cost at most | It cannot |
|---|---|---|---|
| Background blur (3) | Guiding the eye to what is near or far | One or more passes over the whole picture | Blur one figure and keep another sharp at the same distance |
| Beams (3) | A ray that joins two places | 22 particles, 8% | Stop at walls. The game says where it ends |
| Bending (2) | Heat and the wave of a blast | 14 particles, 36% | Bend what is drawn above its layer |
| Black hole (2) | Matter that is pulled in | 58 particles, 112% | Pull the things of the game. That is a rule of the game |
| Bright light (3) | Dazzle in the dark and hot things | One or more passes over the whole picture | Make a thing bright by itself. The game gives it `Glow` |
| Bullets (2) | Seeing where a shot goes | 52 particles, 2% | Find what the bullet hits |
| Celebration (3) | A win or a new level | 135 particles, 36% | Draw the game's own letters. The words are plain text |
| Charging up (3) | Gathering strength before a blow | 84 particles, 139% | Move a figure or raise the stones of a real floor |
| Combo and countdown (2) | Counts and starting signals | 14 particles, 13% | Keep the count. The game says the number with `Say` or stops the effect |
| Comic hit (2) | Drawn-film drama at a hit | No particles | Look right in a calm game. Calm effects leave it out |
| Conditions (7) | A state that stays on a figure | 46 particles, 27% | Choose when it ends. The game calls `End` |
| Digging (4) | Something under or out of the ground | 108 particles, 10% | Change the ground of the game |
| Dissolving (4) | A thing that vanishes or appears | 109 particles, 24% | Take it out of the rules. The game does that |
| Dust and sparks (4) | Air that is alive in a quiet place | 91 particles, 4% | Collide with anything but the ground |
| Embers and ash (2) | A mood after or near a fire | 176 particles, 2% | Set anything on fire |
| Explosions (5) | Bombs, spells and pops | 141 particles, 319% | Hurt anybody, or break real things |
| Fire (5) | Flames that go on | 222 particles, 122% | Spread. The game starts one effect for each place |
| Fireworks (4) | Parties and finales | 541 particles, 5% | Light a world by day |
| Flying magic (5) | Missiles that the game moves | 136 particles, 63% | Aim or hit. The game moves it with `MoveTo` and ends it |
| Healing and strength (4) | Good and bad changes to a figure | 26 particles, 70% | Change a number of the game |
| Heavy hit (2) | A blow that stops the game for a moment | 40 particles, 34% | Freeze a game that does not leave out its steps |
| Hidden things (3) | What one should not or only barely see | 10 particles, 0% | Hide a thing from the rules, only from the eye |
| Hit on a figure (4) | A sign on the figure that was hit | No particles | Work without a `FigureLook` |
| Hit sparks (5) | What flies off the material that is hit | 43 particles, 5% | Know the material. The game picks the effect |
| Ice (3) | Cold that freezes what it meets | 76 particles, 138% | Slow anybody. That is a rule of the game |
| Lamps and glow (4) | Small lights in a flat world | 35 particles, 4% | Cast shadows |
| Lamps in 3D (3) | Lamps that light a world with depth | 170 particles, 14% | Light a flat picture |
| Lightning (4) | A strike between places | 29 particles, 118% | Pick who is hit |
| Magic circles (3) | A mark on the ground for a spell | 57 particles, 72% | Lie on a wall in 3D |
| Marks (3) | What stays after a hit | 55 particles, 2% | Move along with a thing, and more than 64 at once unless the game asks for more |
| Moods (7) | The light of a time of day | Nearly nothing | Replace the lamps of the game |
| Numbers and words (4) | Damage, healing and words | 43 particles, 15% | Draw anything but numbers and short words, and need a font |
| Old screens (3) | A look of an old picture | One or more passes over the whole picture | Leave texts alone when its file covers them |
| On the lens (2) | Weather on the camera | One or more passes over the whole picture | Leave every pixel of pixel art whole |
| Picking up (4) | A reward that flies to its counter | 13 particles, 6% | Count. The game counts and says where the counter is |
| Portals (3) | A way into another place | 37 particles, 97% | Carry anybody. The game does that |
| Scene changes (9) | From one scene to the next | One or more passes over the whole picture | Hold the game still. The game does that with `IsOver` |
| Shaking and flashes (3) | A felt knock | 39 particles, 38% | Flash more than three times in a second |
| Shattering (4) | Things that break into pieces of themselves | 84 particles, 19% | Break a mesh without a `BrokenMesh` |
| Shields (4) | Protection that shows where it is hit | 108 particles, 103% | Stop anything. That is a rule of the game |
| Shine (2) | Drawing the eye to a card | 3 particles, 68% | Work in a world with depth |
| Shots (5) | The muzzle and where a shell strikes | 110 particles, 98% | Choose the weapon or hit |
| Sky and haze (2) | The sky and air of a world with depth | Nearly nothing | Show clouds or weather |
| Smoke (3) | Smoke, steam and dust | 43 particles, 98% | Fill a room, or block sight in the rules |
| Swings (5) | A crescent behind a blade | 68 particles, 11% | Work without the game saying where the blade is |
| Teleport and hologram (3) | A figure that jumps or is only light | 42 particles, 20% | Move the figure. The game does that between |
| Treasure (3) | Something precious and a chest that opens | 48 particles, 38% | Draw the chest. The game draws it and picks the moment |
| Views (5) | A look through something | One or more passes over the whole picture | Keep texts clear when its file covers them |
| Warning areas (3) | A hit that is announced | 0 particles, 30% | Damage anybody when it fills |
| Blasts that are heard (3) | Bangs from small to far away | No particles. At most 8 of a kind at once | Hurt anybody or shake the view. The game does that |
| Drops that are heard (3) | Single drops in a cave, at a tap or after rain | No particles. At most 8 of a kind at once | Ring where a drop is seen to fall. The game does that |
| Filters (4) | Behind a wall, under water, on a radio and on a telephone | No particles. One filter | Know where the wall or the water is. The game says it |
| Fire that is heard (4) | Fires from a torch to a burning house | No particles. At most 8 of a kind at once | Be louder near a fire that is seen unless the game gives it a place |
| Fog and sunbeams (4) | Mist over a lake, fog that parts, and light that is seen in the air | No particles. Passes over the picture at half its size | Be seen in mirrors, or come from lamps |
| Fog in 2D (1) | Fog that lies on the ground of a flat level | No particles. At most 0.1 milliseconds on a good graphics card | Flow around walls |
| Footprints and tracks (4) | Marks of shoes and wheels in snow, sand and mud, and trodden grass | No particles. Under half a millisecond on a good graphics card | Change the ground for the physics, or press by itself. The game says where a foot is |
| Glass (3) | Clear, colored and frosted glass | No particles, but every pixel of it costs | Show its back, or throw a shadow |
| Grass (2) | A meadow or dry grass that moves in the wind | No particles. Under half a millisecond for a million blades on a good graphics card | Know what pushes it, or stay down by itself. The game says both |
| Ground (4) | Gravel, grass, paving and soil, dry or wet | No particles, but every pixel of it costs | Have blades or stones that stand out at the edge |
| Hits that are heard (6) | Blows on wood, stone, metal, glass, water and something soft | No particles. At most 8 of a kind at once | Know the material. The game picks the sound |
| Lake (5) | A lake, a pond, a pool, puddles and light on the ground under water, in a world with depth | No particles. The world is drawn a second time for the mirror | Have waves, flow, or work with a flat camera. "Seen from the side" does |
| Lava (2) | Lava that moves, and a crust with glowing cracks | No particles, but it is the most expensive material | Light anything. The game puts a lamp beside it |
| Magic that is heard (4) | Spells that glitter, sink or heal | No particles. At most 8 of a kind at once | Cast anything. The game does that |
| Metal (4) | Polished, brushed and scratched metal, and gold | No particles | Mirror what moves |
| Rain and snow (7) | Drizzle, a downpour, hail, soft snow, a blizzard, falling ash and a thunderstorm | No particles, but one for a bolt. Up to 0.6 milliseconds on a good graphics card | Come in at the side of a roof, or play its sounds by itself |
| Rain and snow in 2D (4) | Drizzle, a downpour with lightning, soft snow and a blizzard for a flat level | No particles, but one for a bolt. Hardly to be measured on a good graphics card | Know the ledges. The game says where they are |
| Rain that is heard (8) | Rain on earth, leaves, cloth, tin, wood and water | No particles. At most 8 of a kind at once | Know what it falls on. The game picks the sound |
| Rewards that are heard (4) | Short tunes for good news and wins | No particles. At most 8 of a kind at once | Be a song. The Soundtrack Editor makes those |
| River (3) | Water that flows, and a waterfall | 143 particles, 75% | Know its way. The game brings the line |
| Rockets that are heard (3) | Whistling and hissing before a bang | No particles. At most 8 of a kind at once | Bang by itself. The game plays a blast after it |
| Rooms (5) | The echo of a room, a church, a cave, a corridor or a forest | No particles. One echo, for the room of the listener | Know the walls. The game says who is in which room |
| Running water that is heard (4) | A trickle, a stream, rapids and a wide river | No particles. At most 8 of a kind at once | Follow a river on the screen. The game gives it places |
| Sea (2) | Waves up to the horizon | No particles, but every pixel of the water costs | Break on a beach |
| Seen from the side (4) | A calm pond, a stream, waves with splashes, and a view from under water, for a flat level | No particles. Up to 0.4 milliseconds when water fills the view | Let things float, or know who falls in. The game says it |
| Sky at night (3) | Stars, northern lights and shooting stars | Little. Northern lights cost the most | Light the ground in the colors of the northern lights |
| Sky by day (5) | Noon, sunset, clouds, a rainbow and a whole day | Little | Rain by itself, or throw the shadows of clouds |
| Slime and jelly (3) | Green slime, slime of lava, and jelly that wobbles, for a flat game | No particles. Under 0.1 milliseconds | Hurt anybody, or change the size that counts for hits |
| Sounds that move (3) | A bee, a car that passes and thunder that comes late | No particles. At most 8 of a kind at once | Follow a figure by itself. The game moves it |
| Splash (3) | Something falls into water | 628 particles, 23% | Make the ring. The game does that |
| Steps (11) | Steps on the ground that the game names | No particles. At most 8 of a kind at once | Know the ground or the moment of a step. The game says both |
| Swings that are heard (3) | A blade, an axe or a rope that pushes the air | No particles. At most 8 of a kind at once | Hit. The game plays a hit too |
| Thunder (3) | Thunder that is near or far away | No particles. At most 8 of a kind at once | Flash. The game shows the lightning first |
| Waves that are heard (4) | Small waves on a shore up to a storm | No particles. At most 8 of a kind at once | Break where a wave is seen |
| Wind (5) | A breeze, gusts, a storm, a whirlwind and a sandstorm | Whirlwind 421 particles, 138%. Sandstorm 171 particles, 342%. The others nearly nothing | Move the things of the game. The rules ask the wind and do that |
| Wind that is heard (5) | A breeze, a howling wind and a storm | No particles. At most 8 of a kind at once | Bend the grass. The wind of the engine does that |
| Wood and stone (4) | Varnished and raw wood, dry and wet stone | No particles, but every pixel of it costs | Change the outline of a thing |
