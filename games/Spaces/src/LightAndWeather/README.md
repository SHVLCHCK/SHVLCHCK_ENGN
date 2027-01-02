# Light and weather

## What it does

**Lamps and night:** a street at night with street lamps, torches that flicker, and a lamp that you carry. One key turns the lamps of the street off, and another one shows the same street as a flat map, where the engine lights things in another way.

![A street at night with two kinds of lamps and a blue block between them](../../docs/man/img/lamps-and-night.png)

**Sky and weather:** a day goes by in one and a half minutes, with sunrise, sunset and a moon. One key goes from clear to rain to snow. The ground gets wet or white, and your feet leave prints in the snow. The flag shows the wind.

![A meadow in the snow with footprints, trees, a house and a flag](../../docs/man/img/sky-and-weather.png)

**Water:** you swim in a lake and make rings. One key fills it with other water: a mountain lake, a swimming pool or a muddy pond. Beside it, a river flows around rocks and down a waterfall, and carries a brown block with it.

![A lake with rings around the swimmer, and a river with a waterfall](../../docs/man/img/water.png)

**Materials:** a row of things that differ only in their material: gold, metal, wood, stone, two kinds of glass and lava. You can see each one as a box or a ball, and wet or dry.

![Blocks of stone, clear glass, blue glass and lava on paving](../../docs/man/img/materials.png)

## Which files to change

Change the data first. Most ideas need nothing else. Each sky, weather, water and material has a file of its own, and [SFXEDTR](../../../../editors/SFXEDTR/docs/man/README.md) can open it. Its library has many more of them.

| To change | Data | Code | Engine |
|---|---|---|---|
| **Lamps and night:** the map, the lamps and how dark the night is | [placeholder_lamps.json](../data/light-and-weather/lamps-and-night/placeholder_lamps.json) | [LampsSpace.cs](LampsAndNight/LampsSpace.cs) | [Shvlchck.Graphics](../../../../src/Shvlchck.Graphics) |
| **Lamps and night:** what lamps look like | [placeholder_models.json](../data/light-and-weather/lamps-and-night/placeholder_models.json) | [BlockWorld.cs](../../../../src/Shvlchck.Placeholders/BlockWorld.cs) | [Shvlchck.MapRooms](../../../../src/Shvlchck.MapRooms) |
| **Sky and weather:** the meadow, the list of weathers, the flag and the footprints | [placeholder_sky-and-weather.json](../data/light-and-weather/sky-and-weather/placeholder_sky-and-weather.json) | [SkySpace.cs](SkyAndWeather/SkySpace.cs), and [ChangingWeather.cs](SkyAndWeather/ChangingWeather.cs) for going from one weather to the next | [Shvlchck.Effects](../../../../src/Shvlchck.Effects) |
| **Sky and weather:** the day, the rain and the snow | [placeholder_whole-day.json](../data/light-and-weather/sky-and-weather/placeholder_whole-day.json), [placeholder_rain.json](../data/light-and-weather/sky-and-weather/placeholder_rain.json), [placeholder_snow.json](../data/light-and-weather/sky-and-weather/placeholder_snow.json) | The same | The same |
| **Water:** the land, the lake, the river and the swimmer | [placeholder_water.json](../data/light-and-weather/water/placeholder_water.json) | [Lake.cs](Water/Lake.cs) and [WaterSpace.cs](Water/WaterSpace.cs) | The same |
| **Water:** what each water looks like | [placeholder_mountain-lake.json](../data/light-and-weather/water/placeholder_mountain-lake.json), [placeholder_quiet-river.json](../data/light-and-weather/water/placeholder_quiet-river.json) and the others beside them | The same | The same |
| **Materials:** which things there are, and what is around them | [placeholder_materials.json](../data/light-and-weather/materials/placeholder_materials.json) | [MaterialsSpace.cs](Materials/MaterialsSpace.cs) | The same |
| **Materials:** each material | [placeholder_gold.json](../data/light-and-weather/materials/placeholder_gold.json) and the others beside it | The same | The same |

**From blocks to pictures:** the light, the weather, the water and the materials are already the real ones. In the guide, [Lamps in a world with depth](../../../../docs/man/AI-Guide.md#lamps-in-a-world-with-depth) and [Night, lamps and glow](../../../../docs/man/AI-Guide.md#night-lamps-and-glow) have more about lamps, [Rain, snow and thunderstorms](../../../../docs/man/AI-Guide.md#rain-snow-and-thunderstorms) and [Wind, grass, trees and flags](../../../../docs/man/AI-Guide.md#wind-grass-trees-and-flags) about weather, [Water that mirrors the world](../../../../docs/man/AI-Guide.md#water-that-mirrors-the-world) about water, and [Metal, glass, wood and ground](../../../../docs/man/AI-Guide.md#metal-glass-wood-and-ground) about materials. For flat games, there is [Water, weather, slime and jelly in 2D](../../../../docs/man/AI-Guide.md#water-weather-slime-and-jelly-in-2d).

## What usually goes wrong

- **Lava or a lamp glows, but everything around it stays dark.** What glows lights nothing. Draw a `Lamp` beside it.
- **The rain does not make the sky dark.** Use the weather after the sky in each picture, because it changes the sky.
- **The ground is dry at once when the next weather begins.** Each weather has its own wetness. `ContinueFrom` takes over that of the last one.
- **No footprints are seen.** The ground needs its `Marks`, the picture needs `UseGroundMemory`, and there has to be snow.
- **Something in the water is missing.** Draw the water after what stands in it. Only the first water in a picture mirrors the world, so draw the more important one first.
- **Metal looks flat and gray.** It mirrors what is around it, so it needs something there. Give the picture `Surroundings`, and put a few bright things around the metal.
- **Glass looks like a soap bubble.** Its `Thickness` has to be as large as the thing.
