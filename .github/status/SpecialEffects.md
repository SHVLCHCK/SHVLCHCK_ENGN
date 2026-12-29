# SHVLCHCK: Special effects

The library has 173 effects in 49 groups. The cost is what the heaviest effect of a group had in the air at once, and how much of the view it painted, as the editor shows it under the view. A group with no particles costs little: its parts are shapes, words and changes to a figure. A look of the whole picture costs one or more passes over all of it, so use few at once.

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
| Digging (3) | Something under or out of the ground | 108 particles, 10% | Change the ground of the game |
| Dissolving (4) | A thing that vanishes or appears | 109 particles, 24% | Take it out of the rules. The game does that |
| Dust and sparks (4) | Air that is alive in a quiet place | 91 particles, 4% | Collide with anything but the ground |
| Embers and ash (2) | A mood after or near a fire | 176 particles, 2% | Set anything on fire |
| Explosions (5) | Bombs, spells and pops | 141 particles, 319% | Hurt anybody, or break real things |
| Fire (4) | Flames that go on | 222 particles, 122% | Spread. The game starts one effect for each place |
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
| Picking up (3) | A reward that flies to its counter | 13 particles, 6% | Count. The game counts and says where the counter is |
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
| Treasure (2) | Something precious and a chest that opens | 48 particles, 38% | Draw the chest. The game draws it and picks the moment |
| Views (5) | A look through something | One or more passes over the whole picture | Keep texts clear when its file covers them |
| Warning areas (3) | A hit that is announced | 0 particles, 30% | Damage anybody when it fills |

