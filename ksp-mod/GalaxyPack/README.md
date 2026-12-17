# Galaxy Pack (Kerbal Space Program planet mod)

A whole galaxy, built as Kopernicus config files:
- **The Black Hole** sits in the middle. It weighs as much as 1,000 Suns and gives off no light.
- **Every star orbits it**, including our Sun (Kerbin and all its planets come along).
  The stars sit on rings around the black hole, three per ring, making three spiral arms.
- **50 random star systems**: red dwarfs, orange, yellow and white stars and blue giants, each
  with 1 to 3 planets (rocky worlds, ocean worlds, icy worlds and gas giants).
  `GALAXY-LIST.txt` lists them all. They are made by `tools/make_galaxy.py`.

Plus six hand-made star systems:
- **Ember** - a warm orange star with a hot rocky world, **Ember I**.
- **Frostline** - a cold blue-white star with an icy world, **Glacier**.
- **Verdant** - a yellow star with a huge green world, **Sprout**.
- **Tri** - a lone star with one big world, **Threeworld**.
- **40 Eridani** - an orange star with **Erid**, Rocky's heavy home world from the book.
- **Tau Ceti (Project Hail Mary)** - inspired by the book's star. Its third planet, **Adrian**, is a heavy super-Earth with thick CO2 air, the Astrophage homeworld.

Note: The Project Hail Mary system is a fan-made version, not an official copy of the book's data.

## How to try it
1. Install KSP 1.12.5 and [Kopernicus](https://github.com/Kopernicus/Kopernicus) (from CKAN or the mod page).
2. Copy the `GalaxyPack` folder into `GameData`.
3. Start KSP and open the Tracking Station. The new stars show up as new systems.
   The first start after installing takes a few extra minutes while Kopernicus builds the new planets.
4. The stars are very far apart. Use the Hail Mary Jump Drive button (in Astrophage Tech) to get around.

Note for old saves: a ship flying around the Sun itself (not around a planet) ends up near the
black hole, because the black hole is now the middle of everything. Ships around planets are fine.

Version 1.1: fixed a bug in 1.0 that placed a star on top of Kerbin's orbit, which could freeze the game.

Version 1.2: all planets are much bigger (Adrian is 3,000 km, 5x Kerbin), Threeworld has its own star, Tri, and each new star now has its own light and colour (this fixes a flood of star errors in 1.1).
Version 1.3: gravity grows with size. Every planet is as dense as Kerbin, so Threeworld is 1.33 g, Ember I 1.67 g, Glacier 2 g, Sprout 3.33 g and Adrian 5 g.
Version 1.4: adds Rocky's home system, 40 Eridani, with the planet Erid (1,200 km, 2 g, thick ammonia air).
Version 2.0: the galaxy. A black hole in the middle, every star orbiting it, and 50 new star systems.
