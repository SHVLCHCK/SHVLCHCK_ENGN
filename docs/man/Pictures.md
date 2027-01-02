❰ [Back to the manual](README.md)

# Pictures

All 187 pictures of the library. They come from our games, and a game gets a copy of its own.

The command `pictures` lists 181 of them, and can look for a kind, a theme, a style or a view. With `--reserved` it lists [the other 6](#reserved-our-main-characters):

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures
```

To copy one into a game, give its name and the folder of the game. Then the command says how the game shows it, and [the guide](AI-Guide.md#pictures-from-the-library) has examples:

```sh
dotnet run --project tools/Shvlchck.Cli -- pictures red-house games/StarCatch
```

- Each name belongs to a folder in `editors/IMGEDTR/src/data/pictures`, with the picture, its card and mostly the recipe from which it is drawn.
- The images here are not in their real size, which is below each of them in pixels. Something that moves shows one of its pictures.
- Two styles do not fit into one game: choose **pixel art** or **cartoon** first.
- To get one in other colors, open `editors/IMGEDTR`, choose it and press **Change colors**. It becomes a new picture, and this one stays. [Change the colors](../../editors/IMGEDTR/docs/man/Change-Colors.md) says for which pictures this works, and that only the editor from the source can save them.
- A program makes this page from the cards, so please do not write in it. [The guide for developers](../dev/DEVELOPMENT.md#the-library-of-pictures) says how.

| Part | Pictures |
|---|---|
| [People](#people) | 14 |
| [Animals and creatures](#animals-and-creatures) | 15 |
| [Houses](#houses) | 8 |
| [Plants](#plants) | 32 |
| [Fences](#fences) | 7 |
| [Things](#things) | 74 |
| [Ground and walls](#ground-and-walls) | 29 |
| [Far away](#far-away) | 2 |
| [Reserved: our main characters](#reserved-our-main-characters) | 6 |

## People

| | | | |
|---|---|---|---|
| ![Baker](img/pictures/baker.png) | ![Beekeeper](img/pictures/beekeeper.png) | ![Child](img/pictures/child.png) | ![Grandmother](img/pictures/grandmother.png) |
| **baker**: A baker who walks and fights with a rolling pin. From 4 sides. *pixel art, from above, 104 x 112* | **beekeeper**: A beekeeper who walks and fights. From 4 sides. *pixel art, from above, 96 x 108* | **child**: A child with a green hat who stands and talks. From 4 sides. *pixel art, from above, 48 x 72* | **grandmother**: A grandmother who walks and fights. From 4 sides. *pixel art, from above, 100 x 108* |
| ![Smith](img/pictures/smith.png) | ![Talking baker](img/pictures/talking-baker.png) | ![Talking beekeeper](img/pictures/talking-beekeeper.png) | ![Talking grandmother](img/pictures/talking-grandmother.png) |
| **smith**: A smith who walks and fights with a hammer. From 4 sides. *pixel art, from above, 124 x 124* | **talking-baker**: A baker with empty hands who stands and talks. From 4 sides. *pixel art, from above, 56 x 92* | **talking-beekeeper**: A beekeeper with empty hands who stands and talks. From 4 sides. *pixel art, from above, 64 x 96* | **talking-grandmother**: A grandmother with empty hands who stands and talks. From 4 sides. *pixel art, from above, 56 x 92* |
| ![Talking smith](img/pictures/talking-smith.png) | ![Cartoon baker](img/pictures/cartoon-baker.png) | ![Cartoon beekeeper](img/pictures/cartoon-beekeeper.png) | ![Cartoon grandmother](img/pictures/cartoon-grandmother.png) |
| **talking-smith**: A smith with empty hands who stands and talks. From 4 sides. *pixel art, from above, 68 x 96* | **cartoon-baker**: A baker with a tall white hat and a rolling pin who stands and talks. *cartoon, in 3D, 86 x 201* | **cartoon-beekeeper**: A beekeeper with a yellow hat and a jar of honey who stands and talks. *cartoon, in 3D, 111 x 187* | **cartoon-grandmother**: A grandmother with glasses and a cup who stands and talks. *cartoon, in 3D, 83 x 186* |
| ![Cartoon smith](img/pictures/cartoon-smith.png) | ![Cartoon visitor](img/pictures/cartoon-visitor.png) |  |  |
| **cartoon-smith**: A smith with a black beard and a hammer who stands and talks. *cartoon, in 3D, 98 x 170* | **cartoon-visitor**: A mole with a red hat, glasses and a stick who stands and talks. *cartoon, in 3D, 100 x 149* |  |  |

## Animals and creatures

| | | | |
|---|---|---|---|
| ![Bees](img/pictures/bees.png) | ![Boar](img/pictures/boar.png) | ![Honeyguide](img/pictures/honeyguide.png) | ![Rat](img/pictures/rat.png) |
| **bees**: A small swarm of bees that flies. *pixel art, from above, 48 x 60* | **boar**: A boar that warns, attacks, rests and gets beaten. From 16 sides. *pixel art, from above, 76 x 88* | **honeyguide**: A small bird that sits and flies. From 16 sides. *pixel art, from above, 40 x 48* | **rat**: A large rat that warns, attacks, rests and gets beaten. From 16 sides. *pixel art, from above, 72 x 84* |
| ![Toad](img/pictures/toad.png) | ![Bee from the side](img/pictures/side-bee.png) | ![Beetle from the side](img/pictures/side-beetle.png) | ![Frog from the side](img/pictures/side-frog.png) |
| **toad**: A fat toad that warns, attacks, rests and gets beaten. From 16 sides. *pixel art, from above, 46 x 62* | **side-bee**: A round bee that flies, turns and gets squashed. *pixel art, from the side, 56 x 48* | **side-beetle**: A beetle that walks, turns and gets squashed. *pixel art, from the side, 56 x 40* | **side-frog**: A frog that sits, jumps, turns and gets squashed. *pixel art, from the side, 64 x 64* |
| ![Cartoon bee](img/pictures/cartoon-bee.png) | ![Cartoon big clod](img/pictures/cartoon-big-clod.png) | ![Cartoon boar](img/pictures/cartoon-boar.png) | ![Cartoon clod](img/pictures/cartoon-clod.png) |
| **cartoon-bee**: A bee that looks angry and hovers with beating wings. *cartoon, from the side, 144 x 157* | **cartoon-big-clod**: A large living clod of earth with arms, and its movements. *cartoon, in 3D, 186 x 180* | **cartoon-boar**: A boar that walks, attacks and falls. *cartoon, in 3D, 112 x 110* | **cartoon-clod**: A small living clod of earth with eyes, and its movements. *cartoon, in 3D, 92 x 118* |
| ![Cartoon lantern mole](img/pictures/cartoon-lantern-mole.png) | ![Cartoon rat](img/pictures/cartoon-rat.png) | ![Cartoon toad](img/pictures/cartoon-toad.png) |  |
| **cartoon-lantern-mole**: A mole with a lantern, and its movements. *cartoon, in 3D, 120 x 104* | **cartoon-rat**: A rat that walks, attacks and falls. *cartoon, in 3D, 102 x 93* | **cartoon-toad**: A toad that hops, spits and falls. *cartoon, in 3D, 95 x 84* |  |

## Houses

| | | | |
|---|---|---|---|
| ![Blue house](img/pictures/blue-house.png) | ![Red house](img/pictures/red-house.png) | ![Shed](img/pictures/shed.png) | ![Tall house](img/pictures/tall-house.png) |
| **blue-house**: A small house with a blue roof, a chimney and flowers below its window. *pixel art, from above, 196 x 190* | **red-house**: A small house with a red roof, a chimney and flowers below its window. *pixel art, from above, 196 x 190* | **shed**: A wooden shed with a grey roof of old boards, one of them patched, and a pile of firewood beside it. *pixel art, from above, 128 x 92* | **tall-house**: A narrow house with two floors, seen from its gable side, with a green roof, a round window and a chimney. *pixel art, from above, 124 x 186* |
| ![Cartoon cottage](img/pictures/cartoon-cottage.png) | ![Cartoon round house](img/pictures/cartoon-round-house.png) | ![Cartoon shed](img/pictures/cartoon-shed.png) | ![Cartoon tall house](img/pictures/cartoon-tall-house.png) |
| **cartoon-cottage**: A wide cottage with a red tiled roof, a stone chimney, a green door, and a window with shutters and a flower box. *cartoon, from above, 742 x 486* | **cartoon-round-house**: A round house with clay walls, a large roof of straw bundles, a blue door, two round windows and ivy. *cartoon, from above, 502 x 450* | **cartoon-shed**: A wooden shed with a slanted roof of old boards, one of them patched, and a pile of firewood beside it. *cartoon, from above, 332 x 270* | **cartoon-tall-house**: A narrow house with two floors, seen from its gable side: blue roof tiles, white walls with dark beams, a red door and a round window. *cartoon, from above, 474 x 506* |

## Plants

| | | | |
|---|---|---|---|
| ![Apple tree](img/pictures/apple-tree.png) | ![Bush](img/pictures/bush.png) | ![Fern](img/pictures/fern.png) | ![Flowers](img/pictures/flowers.png) |
| **apple-tree**: A small tree full of red apples. *pixel art, from above, 64 x 78* | **bush**: A round bush with red berries. *pixel art, from above, 52 x 48* | **fern**: A low fern. It lies flat, so people walk over it. *pixel art, from above, 32 x 32* | **flowers**: A few small red and purple flowers. They lie flat, so people walk over them. *pixel art, from above, 32 x 32* |
| ![Glowing mushrooms](img/pictures/glowing-mushrooms.png) | ![Mushrooms](img/pictures/mushrooms.png) | ![Old tree](img/pictures/old-tree.png) | ![Pine](img/pictures/pine.png) |
| **glowing-mushrooms**: Three large blue mushrooms that look as if they glow. *pixel art, from above, 44 x 44* | **mushrooms**: Three small red mushrooms. They lie flat, so people walk over them. *pixel art, from above, 32 x 32* | **old-tree**: A huge old tree with a wide crown and a hole in its trunk. *pixel art, from above, 168 x 186* | **pine**: A tall dark pine. *pixel art, from above, 76 x 142* |
| ![Small tree](img/pictures/small-tree.png) | ![Thick root](img/pictures/thick-root.png) | ![Thin root](img/pictures/thin-root.png) | ![Tree](img/pictures/tree.png) |
| **small-tree**: A small tree with a round green crown, for maps with little room. *pixel art, from above, 64 x 86* | **thick-root**: A thick root that comes up from the ground on three legs. *pixel art, from above, 52 x 60* | **thin-root**: A thin root that lies flat on the ground. *pixel art, from above, 44 x 28* | **tree**: A tree with a round green crown. *pixel art, from above, 92 x 132* |
| ![Bluebells from the side](img/pictures/side-bluebells.png) | ![Bush from the side](img/pictures/side-bush.png) | ![Daisies from the side](img/pictures/side-daisies.png) | ![Fern from the side](img/pictures/side-fern.png) |
| **side-bluebells**: Two bluebells that bow their heads. *pixel art, from the side, 20 x 22* | **side-bush**: A wide green bush. *pixel art, from the side, 56 x 34* | **side-daisies**: Two white daisies. *pixel art, from the side, 20 x 20* | **side-fern**: A fern with long leaves. *pixel art, from the side, 30 x 20* |
| ![Mushrooms from the side](img/pictures/side-mushrooms.png) | ![Roots from the side](img/pictures/side-roots.png) | ![Tall grass from the side](img/pictures/side-tall-grass.png) | ![Tree from the side](img/pictures/side-tree.png) |
| **side-mushrooms**: A large red mushroom and a small one. *pixel art, from the side, 22 x 18* | **side-roots**: Thin roots that hang from the ceiling. *pixel art, from the side, 24 x 28* | **side-tall-grass**: A tuft of tall grass. *pixel art, from the side, 20 x 20* | **side-tree**: A tree with a thick green crown. *pixel art, from the side, 92 x 116* |
| ![Vine from the side](img/pictures/side-vine.png) | ![Cartoon apple tree](img/pictures/cartoon-apple-tree.png) | ![Cartoon berry bush](img/pictures/cartoon-berry-bush.png) | ![Cartoon fir](img/pictures/cartoon-fir.png) |
| **side-vine**: A vine with leaves that hangs from the ceiling. *pixel art, from the side, 24 x 56* | **cartoon-apple-tree**: A leafy tree with a round crown, red apples and a short thick trunk. *cartoon, from above, 420 x 387* | **cartoon-berry-bush**: A round light green bush with blue berries. *cartoon, from above, 170 x 145* | **cartoon-fir**: A tall dark fir whose branches hang down in rows like the feathers of a bird. *cartoon, from above, 282 x 307* |
| ![Cartoon wild flowers](img/pictures/cartoon-wild-flowers.png) | ![Cartoon bush](img/pictures/cartoon-bush.png) | ![Cartoon clover](img/pictures/cartoon-clover.png) | ![Cartoon flowers](img/pictures/cartoon-flowers.png) |
| **cartoon-wild-flowers**: Nine wild flowers with long stems: red poppies, white daisies and bluebells. *cartoon, from above, 152 x 124* | **cartoon-bush**: A round green bush with red berries. *cartoon, from the side, 128 x 128* | **cartoon-clover**: A clover with four leaves, for luck. *cartoon, from the side, 158 x 202* | **cartoon-flowers**: Three flowers in pink, white and blue. *cartoon, from the side, 128 x 128* |
| ![Cartoon grass](img/pictures/cartoon-grass.png) | ![Cartoon mushrooms](img/pictures/cartoon-mushrooms.png) | ![Cartoon pine](img/pictures/cartoon-pine.png) | ![Cartoon tree](img/pictures/cartoon-tree.png) |
| **cartoon-grass**: A tuft of grass. *cartoon, from the side, 128 x 128* | **cartoon-mushrooms**: Two red mushrooms with white spots. *cartoon, from the side, 128 x 128* | **cartoon-pine**: A pine with three layers and a dark line around it. *cartoon, from the side, 128 x 128* | **cartoon-tree**: A round tree with a dark line around it. *cartoon, from the side, 128 x 128* |

## Fences

| | | | |
|---|---|---|---|
| ![Hedge](img/pictures/hedge.png) | ![Low wall](img/pictures/low-wall.png) | ![Wooden fence](img/pictures/wooden-fence.png) | ![Cartoon hedge](img/pictures/cartoon-hedge.png) |
| **hedge**: A thick hedge with a few white blossoms and a piece for every way it can go on. *pixel art, from above, 32 x 51* | **low-wall**: A low wall of grey stones with flat ones on top, and a piece for every way it can go on. *pixel art, from above, 32 x 47* | **wooden-fence**: A wooden fence with a piece for every way it can go on, and a gate that opens. *pixel art, from above, 68 x 104* | **cartoon-hedge**: A thick green hedge with a few white blossoms and a piece for every way it can go on. *cartoon, from above, 124 x 158* |
| ![Cartoon high wall](img/pictures/cartoon-high-wall.png) | ![Cartoon low wall](img/pictures/cartoon-low-wall.png) | ![Cartoon wooden fence](img/pictures/cartoon-wooden-fence.png) |  |
| **cartoon-high-wall**: A high wall of sandstone with battlements, a piece for every way it can go on, and a gateway with two doors that open. *cartoon, from above, 214 x 229* | **cartoon-low-wall**: A low wall of grey stones with flat ones on top, and a piece for every way it can go on. *cartoon, from above, 96 x 113* | **cartoon-wooden-fence**: A picket fence with thick posts, a piece for every way it can go on, and a gate that opens. *cartoon, from above, 182 x 149* |  |

## Things

| | | | |
|---|---|---|---|
| ![Barrel](img/pictures/barrel.png) | ![Beehive](img/pictures/beehive.png) | ![Bench](img/pictures/bench.png) | ![Bones](img/pictures/bones.png) |
| **barrel**: A wooden barrel with two iron bands. *pixel art, from above, 36 x 50* | **beehive**: A round hive of straw on a wooden bench. *pixel art, from above, 40 x 52* | **bench**: A wooden bench with a back and iron legs, seen from the front. *pixel art, from above, 68 x 42* | **bones**: A few old bones on the ground. They lie flat, so people walk over them. *pixel art, from above, 32 x 32* |
| ![Burrow hole](img/pictures/burrow-hole.png) | ![Campfire](img/pictures/campfire.png) | ![Chest](img/pictures/chest.png) | ![Crate](img/pictures/crate.png) |
| **burrow-hole**: A large hole with roots that leads under the ground. *pixel art, from above, 60 x 48* | **campfire**: A campfire in a ring of stones. It does not move. *pixel art, from above, 50 x 58* | **chest**: A wooden treasure chest, shut and open. *pixel art, from above, 40 x 54* | **crate**: A closed wooden crate. *pixel art, from above, 36 x 46* |
| ![Earth pile](img/pictures/earth-pile.png) | ![Great mound](img/pictures/great-mound.png) | ![Hole](img/pictures/hole.png) | ![Lantern](img/pictures/lantern.png) |
| **earth-pile**: A pile of loose earth with a few small stones. *pixel art, from above, 44 x 44* | **great-mound**: A huge mound of earth with grass on top. It moves, because something large digs below it. *pixel art, from above, 160 x 132* | **hole**: A small hole that somebody has dug. *pixel art, from above, 40 x 34* | **lantern**: A dark iron lantern, and the light in it as a piece of its own. *pixel art, from above, 20 x 30* |
| ![Log](img/pictures/log.png) | ![Mill sails](img/pictures/mill-sails.png) | ![Moving mound](img/pictures/moving-mound.png) | ![Post](img/pictures/post.png) |
| **log**: A log that lies on the ground, with leaves on top. *pixel art, from above, 76 x 38* | **mill-sails**: The four sails of a windmill. *pixel art, from above, 112 x 100* | **moving-mound**: A mound of earth that moves, because something digs below it. *pixel art, from above, 96 x 80* | **post**: A wooden post with a yellow band. *pixel art, from above, 28 x 62* |
| ![Rubble](img/pictures/rubble.png) | ![Sacks](img/pictures/sacks.png) | ![Signpost](img/pictures/signpost.png) | ![Spit](img/pictures/spit.png) |
| **rubble**: A low heap of earth and stones that lies flat on the ground. *pixel art, from above, 40 x 40* | **sacks**: Sacks of flour: one, two or three together. *pixel art, from above, 36 x 46* | **signpost**: A wooden sign that points to the right. *pixel art, from above, 48 x 62* | **spit**: A drop of purple spit that flies. *pixel art, from above, 44 x 44* |
| ![Stink cloud](img/pictures/stink-cloud.png) | ![Stone](img/pictures/stone.png) | ![Stone pillar](img/pictures/stone-pillar.png) | ![Street lamp](img/pictures/street-lamp.png) |
| **stink-cloud**: A green cloud that drifts. *pixel art, from above, 128 x 120* | **stone**: A round gray stone with moss at its foot. *pixel art, from above, 40 x 40* | **stone-pillar**: A round pillar of gray stones. *pixel art, from above, 44 x 86* | **street-lamp**: An iron street lamp with a yellow light. *pixel art, from above, 40 x 86* |
| ![Stump](img/pictures/stump.png) | ![Tunnel door](img/pictures/tunnel-door.png) | ![Well](img/pictures/well.png) | ![Window](img/pictures/window.png) |
| **stump**: What is left of a tree after somebody cut it down. *pixel art, from above, 44 x 40* | **tunnel-door**: The way into a tunnel, open and filled up with earth. *pixel art, from above, 40 x 36* | **well**: A round stone well with a small red roof and a bucket. *pixel art, from above, 76 x 92* | **window**: A small window for a wall, and the light in it as a piece of its own. *pixel art, from above, 28 x 16* |
| ![Boulder from the side](img/pictures/side-boulder.png) | ![Flag from the side](img/pictures/side-flag.png) | ![Golden egg from the side](img/pictures/side-golden-egg.png) | ![Pebbles from the side](img/pictures/side-pebbles.png) |
| **side-boulder**: A large gray stone. *pixel art, from the side, 34 x 24* | **side-flag**: A flag for a checkpoint: down, on its way up, and waving. *pixel art, from the side, 64 x 80* | **side-golden-egg**: A golden egg to find. It floats and shines. *pixel art, from the side, 64 x 80* | **side-pebbles**: A few small gray stones. *pixel art, from the side, 22 x 10* |
| ![Platform from the side](img/pictures/side-platform.png) | ![Round door from the side](img/pictures/side-round-door.png) | ![Seed from the side](img/pictures/side-seed.png) | ![Spikes from the side](img/pictures/side-spikes.png) |
| **side-platform**: A wooden platform in pieces: its left end, its middle, its right end, and one that stands alone. *pixel art, from the side, 64 x 80* | **side-round-door**: A round door for the end of a level, closed and while it opens. *pixel art, from the side, 64 x 80* | **side-seed**: A glowing seed to collect. It floats and turns. *pixel art, from the side, 64 x 80* | **side-spikes**: Sharp spikes that stand on the ground. *pixel art, from the side, 64 x 80* |
| ![Stump from the side](img/pictures/side-stump.png) | ![Cartoon barrel](img/pictures/cartoon-barrel.png) | ![Cartoon bench](img/pictures/cartoon-bench.png) | ![Cartoon crate](img/pictures/cartoon-crate.png) |
| **side-stump**: What is left of a tree after somebody cut it down. *pixel art, from the side, 36 x 24* | **cartoon-barrel**: A wooden barrel with a lid and two iron hoops. *cartoon, from above, 134 x 144* | **cartoon-bench**: A park bench with wooden boards and iron legs, seen from the front. *cartoon, from above, 238 x 140* | **cartoon-crate**: A wooden crate with a frame, a diagonal board and nails. *cartoon, from above, 138 x 136* |
| ![Cartoon market stall](img/pictures/cartoon-market-stall.png) | ![Cartoon signpost](img/pictures/cartoon-signpost.png) | ![Cartoon street lamp](img/pictures/cartoon-street-lamp.png) | ![Cartoon well](img/pictures/cartoon-well.png) |
| **cartoon-market-stall**: A market stall with a red and white striped cloth above trays of apples, cabbages and oranges. *cartoon, from above, 474 x 276* | **cartoon-signpost**: A wooden post with two signs like arrows, one to the right and one to the left, and stones at its foot. *cartoon, from above, 244 x 203* | **cartoon-street-lamp**: An iron street lamp with a burning light behind its glass. *cartoon, from above, 242 x 273* | **cartoon-well**: A round stone well with water in it, a bucket on a rope, a crank and a small roof of red boards. *cartoon, from above, 348 x 242* |
| ![Cartoon badger boots](img/pictures/cartoon-badger-boots.png) | ![Cartoon beekeeper hat](img/pictures/cartoon-beekeeper-hat.png) | ![Cartoon bell](img/pictures/cartoon-bell.png) | ![Cartoon brick](img/pictures/cartoon-brick.png) |
| **cartoon-badger-boots**: Dark boots that look like the feet of a badger, with claws. *cartoon, from the side, 207 x 162* | **cartoon-beekeeper-hat**: A yellow hat with a net against bees. *cartoon, from the side, 208 x 186* | **cartoon-bell**: A golden bell on a long rope. *cartoon, from the side, 118 x 495* | **cartoon-brick**: A red brick. *cartoon, from the side, 144 x 91* |
| ![Cartoon bundle](img/pictures/cartoon-bundle.png) | ![Cartoon candle helmet](img/pictures/cartoon-candle-helmet.png) | ![Cartoon chair](img/pictures/cartoon-chair.png) | ![Cartoon chest](img/pictures/cartoon-chest.png) |
| **cartoon-bundle**: A full bag with a spoon and a toy that look out of it. *cartoon, from the side, 84 x 123* | **cartoon-candle-helmet**: A golden helmet with a burning candle on top. *cartoon, from the side, 188 x 182* | **cartoon-chair**: A wooden chair with a high back. *cartoon, from the side, 79 x 145* | **cartoon-chest**: A wooden treasure chest with iron bands, shut, and open with gold in it. *cartoon, from the side, 126 x 148* |
| ![Cartoon cooking pot](img/pictures/cartoon-cooking-pot.png) | ![Cartoon cracked bell](img/pictures/cartoon-cracked-bell.png) | ![Cartoon felt slippers](img/pictures/cartoon-felt-slippers.png) | ![Cartoon hobnailed boots](img/pictures/cartoon-hobnailed-boots.png) |
| **cartoon-cooking-pot**: A blue cooking pot that lies upside down, like a helmet. *cartoon, from the side, 224 x 123* | **cartoon-cracked-bell**: A golden bell with a crack. *cartoon, from the side, 158 x 229* | **cartoon-felt-slippers**: Two soft blue slippers with yellow balls on their tips. *cartoon, from the side, 220 x 122* | **cartoon-hobnailed-boots**: Two brown boots with iron nails below. *cartoon, from the side, 207 x 169* |
| ![Cartoon honey cake](img/pictures/cartoon-honey-cake.png) | ![Cartoon honey spoon](img/pictures/cartoon-honey-spoon.png) | ![Cartoon horseshoe](img/pictures/cartoon-horseshoe-magnet.png) | ![Cartoon jar of bees](img/pictures/cartoon-jar-of-bees.png) |
| **cartoon-honey-cake**: A piece of cake with honey, cream and a cherry. *cartoon, from the side, 184 x 159* | **cartoon-honey-spoon**: A wooden spoon that drips with honey. *cartoon, from the side, 165 x 214* | **cartoon-horseshoe-magnet**: A red horseshoe with bright ends, like a magnet. *cartoon, from the side, 182 x 196* | **cartoon-jar-of-bees**: A jar with a bee in it. *cartoon, from the side, 122 x 173* |
| ![Cartoon jar of honey](img/pictures/cartoon-jar-of-honey.png) | ![Cartoon jar of thunder](img/pictures/cartoon-jar-of-thunder.png) | ![Cartoon pickaxe](img/pictures/cartoon-pickaxe.png) | ![Cartoon red hat](img/pictures/cartoon-red-hat.png) |
| **cartoon-jar-of-honey**: A jar full of honey. *cartoon, from the side, 122 x 173* | **cartoon-jar-of-thunder**: A jar with lightning in it. *cartoon, from the side, 122 x 173* | **cartoon-pickaxe**: A pickaxe with a wooden handle. *cartoon, from the side, 192 x 193* | **cartoon-red-hat**: A red pointed hat with a white ball at its tip. *cartoon, from the side, 185 x 174* |
| ![Cartoon rock](img/pictures/cartoon-rock.png) | ![Cartoon rolling boots](img/pictures/cartoon-rolling-boots.png) | ![Cartoon rope](img/pictures/cartoon-rope.png) | ![Cartoon signs for doors](img/pictures/cartoon-round-signs.png) |
| **cartoon-rock**: A gray rock with a dark line around it. *cartoon, from the side, 128 x 128* | **cartoon-rolling-boots**: Two red boots on wheels. *cartoon, from the side, 209 x 168* | **cartoon-rope**: A long rope with knots that hangs down. *cartoon, from the side, 45 x 467* | **cartoon-round-signs**: Six round wooden signs for doors: a pickaxe for a fight, a chest for a treasure, a house for something lost, a mole for a visitor, a lantern for a rest, and a key. *cartoon, from the side, 116 x 115* |
| ![Cartoon shovel](img/pictures/cartoon-shovel.png) | ![Cartoon spark](img/pictures/cartoon-spark.png) | ![Cartoon spit](img/pictures/cartoon-spit.png) | ![Cartoon stool](img/pictures/cartoon-stool.png) |
| **cartoon-shovel**: A shovel with a wooden handle. *cartoon, from the side, 184 x 184* | **cartoon-spark**: A yellow spark that flies to the right. *cartoon, from the side, 185 x 73* | **cartoon-spit**: A drop of green spit that flies to the right. *cartoon, from the side, 157 x 82* | **cartoon-stool**: A round wooden stool with three legs. *cartoon, from the side, 77 x 83* |
| ![Cartoon stump](img/pictures/cartoon-stump.png) | ![Cartoon trowels](img/pictures/cartoon-trowels.png) |  |  |
| **cartoon-stump**: What is left of a tree, with its rings on top. *cartoon, from the side, 128 x 128* | **cartoon-trowels**: Two small trowels, one for each hand. *cartoon, from the side, 162 x 168* |  |  |

## Ground and walls

| | | | |
|---|---|---|---|
| ![Burrow ground](img/pictures/burrow-ground.png) | ![Forest ground](img/pictures/forest-ground.png) | ![Mill ground](img/pictures/mill-ground.png) | ![Orchard ground](img/pictures/orchard-ground.png) |
| **burrow-ground**: The floor of a burrow with a path, soft earth, dark water and walls of earth. *pixel art, from above, 256 x 256* | **forest-ground**: The floor of a forest with a path, soft earth, water and rocks. *pixel art, from above, 256 x 256* | **mill-ground**: The yard of a mill with a road, tiles, a field, tall grass, loose earth, water, a ditch and walls. *pixel art, from above, 256 x 256* | **orchard-ground**: Grass with a road, a stone floor, a field, tall grass, loose earth, water, a ditch and walls. *pixel art, from above, 256 x 256* |
| ![Tunnel ground](img/pictures/tunnel-ground.png) | ![Village ground](img/pictures/village-ground.png) | ![Ground from the side](img/pictures/side-ground.png) | ![Cartoon village ground](img/pictures/cartoon-village-ground.png) |
| **tunnel-ground**: Tunnels with a road, a stone floor, gravel, loose earth, water, a ditch and walls of earth. *pixel art, from above, 256 x 256* | **village-ground**: Meadow with a path, soft earth, water, and walls of stone with grass on top. *pixel art, from above, 256 x 256* | **side-ground**: Ground with grass and slopes, loose earth, and ledges made of planks. *pixel art, from the side, 128 x 128* | **cartoon-village-ground**: Meadow with small daisies, a sandy path, soft earth, water, and walls of grey stone with grass on top. *cartoon, from above, 768 x 768* |
| ![Cartoon boards](img/pictures/cartoon-boards.png) | ![Cartoon brick wall](img/pictures/cartoon-brick-wall.png) | ![Cartoon burrow pillar](img/pictures/cartoon-burrow-pillar.png) | ![Cartoon burrow wall](img/pictures/cartoon-burrow-wall.png) |
| **cartoon-boards**: Light boards that go up. A game gives them any color. *cartoon, in 3D, 256 x 256* | **cartoon-brick-wall**: A wall of brown bricks. *cartoon, in 3D, 256 x 256* | **cartoon-burrow-pillar**: Dark brown wood for the posts of a tunnel. *cartoon, in 3D, 256 x 256* | **cartoon-burrow-wall**: Brown earth with long roots that hang down. *cartoon, in 3D, 256 x 256* |
| ![Cartoon cellar floor](img/pictures/cartoon-cellar-floor.png) | ![Cartoon cellar top](img/pictures/cartoon-cellar-top.png) | ![Cartoon cellar wall](img/pictures/cartoon-cellar-wall.png) | ![Cartoon corridor floor](img/pictures/cartoon-corridor-floor.png) |
| **cartoon-cellar-floor**: Large blue and gray stone slabs. *cartoon, in 3D, 256 x 256* | **cartoon-cellar-top**: Blue and gray stone for the upper side of a wall. *cartoon, in 3D, 256 x 256* | **cartoon-cellar-wall**: A wall of blue and green stones. *cartoon, in 3D, 256 x 256* | **cartoon-corridor-floor**: A floor of purple tiles, light and dark in turns. *cartoon, in 3D, 256 x 256* |
| ![Cartoon corridor pillar](img/pictures/cartoon-corridor-pillar.png) | ![Cartoon corridor top](img/pictures/cartoon-corridor-top.png) | ![Cartoon corridor wall](img/pictures/cartoon-corridor-wall.png) | ![Cartoon earth floor](img/pictures/cartoon-earth-floor.png) |
| **cartoon-corridor-pillar**: Dark red boards, for pillars and doors. *cartoon, in 3D, 256 x 256* | **cartoon-corridor-top**: Plain purple for the upper side of a wall. *cartoon, in 3D, 256 x 256* | **cartoon-corridor-wall**: A wall with dark wood below and purple striped paper above. *cartoon, in 3D, 256 x 256* | **cartoon-earth-floor**: Dark brown earth with a few small stones. *cartoon, in 3D, 256 x 256* |
| ![Cartoon grass ground](img/pictures/cartoon-grass-ground.png) | ![Cartoon hole rim](img/pictures/cartoon-hole-rim.png) | ![Cartoon leaves](img/pictures/cartoon-leaves.png) | ![Cartoon path](img/pictures/cartoon-path.png) |
| **cartoon-grass-ground**: Green grass with a few light dots. *cartoon, in 3D, 256 x 256* | **cartoon-hole-rim**: Light earth for the rim of a hole. *cartoon, in 3D, 256 x 256* | **cartoon-leaves**: Light patches for the crowns of trees. A game gives them any color. *cartoon, in 3D, 256 x 256* | **cartoon-path**: A light brown path with small stones. *cartoon, in 3D, 256 x 256* |
| ![Cartoon plaster](img/pictures/cartoon-plaster.png) | ![Cartoon roof tiles](img/pictures/cartoon-roof-tiles.png) | ![Cartoon soft earth](img/pictures/cartoon-soft-earth.png) | ![Cartoon stone wall](img/pictures/cartoon-stone-wall.png) |
| **cartoon-plaster**: Light plaster for the walls of houses. A game gives it any color. *cartoon, in 3D, 256 x 256* | **cartoon-roof-tiles**: Light tiles for roofs. A game gives them any color. *cartoon, in 3D, 256 x 256* | **cartoon-soft-earth**: Light brown earth with many small stones, for places where somebody can dig. *cartoon, in 3D, 256 x 256* | **cartoon-stone-wall**: A wall of dark gray stones, also for pillars. *cartoon, in 3D, 256 x 256* |
| ![Cartoon wall top](img/pictures/cartoon-wall-top.png) |  |  |  |
| **cartoon-wall-top**: Brown earth for the upper side of a wall. *cartoon, in 3D, 256 x 256* |  |  |  |

## Far away

| | |
|---|---|
| ![Far hills](img/pictures/far-hills.png) | ![Near hills](img/pictures/near-hills.png) |
| **far-hills**: A light sky with clouds and blue hills, for the very back. *pixel art, from the side, 1024 x 896* | **near-hills**: Green hills with trees, in front of the sky. It repeats to the side. *pixel art, from the side, 896 x 224* |

## Reserved: our main characters

They belong to our stories. Use one only when somebody asks for it. The command lists them with `pictures --reserved`, and copies one only with `--reserved` at the end.

| | | | |
|---|---|---|---|
| ![Heroine from above](img/pictures/heroine-from-above.png) | ![Heroine in battle](img/pictures/heroine-in-battle.png) | ![Honey badger](img/pictures/honey-badger.png) | ![Heroine from the side](img/pictures/heroine-from-the-side.png) |
| **heroine-from-above**: Our heroine with her shovel. She walks, runs, rolls, swings and digs. From 16 sides. *pixel art, from above, 56 x 92* | **heroine-in-battle**: Our heroine with her shovel, with the movements for battles in turns. From 4 sides. *pixel art, from above, 96 x 104* | **honey-badger**: The giant honey badger of Deep Sett, with all movements of a boss. From 16 sides. *pixel art, from above, 168 x 232* | **heroine-from-the-side**: Our heroine with her shovel, for games with running and jumping. She looks to the right. *pixel art, from the side, 80 x 90* |
| ![Cartoon heroine](img/pictures/cartoon-heroine.png) | ![Cartoon landlord](img/pictures/cartoon-landlord.png) |  |  |
| **cartoon-heroine**: Our heroine with all movements for fights in 3D rooms. She has five hats, five pairs of boots, a shovel, a pickaxe and two trowels. *cartoon, in 3D, 93 x 204* | **cartoon-landlord**: The Landlord, the boss of ActionRoguelite, with all of his movements. *cartoon, in 3D, 286 x 267* |  |  |

***

❰ [Back to the manual](README.md)
