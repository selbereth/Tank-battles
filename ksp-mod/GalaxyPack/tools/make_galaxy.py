#!/usr/bin/env python3
"""Generates the Galaxy Pack config files.

Run from the GalaxyPack folder:  python3 tools/make_galaxy.py
Writes Systems/*.cfg (the hand-made systems), Systems/BlackHole.cfg and
Systems/Galaxy/*.cfg (50 random star systems, always the same because the
random seed is fixed).

Layout: a black hole sits in the middle. Every star, including the Sun,
orbits it on circular rings 3e12 m apart, three stars per ring, which makes
three spiral arms. Stars on the same ring never get close to each other.
"""
import math
import os
import random

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
SYSTEMS = os.path.join(ROOT, "Systems")
GALAXY = os.path.join(SYSTEMS, "Galaxy")

SUN_GM = 1.1723328e18
BH_GM = SUN_GM * 1000          # the black hole weighs as much as 1000 Suns
RING0 = 1.0e13                  # first ring: 10 trillion metres from the black hole
RING_STEP = 3.0e12              # rings are 3 trillion metres apart
RINGS = 19
ARMS = 3
TWIST_DEG = 14                  # each ring turns a bit more, so the arms curve
STAR_SOI = 3.0e11
SUN_SOI = 1.2e12

HEAD = "@Kopernicus:FOR[GalaxyPack]\n{\n"


def col(rgb, a=1):
    return ",".join(str(round(x, 3)) for x in rgb) + f",{a}"


def dim(rgb, f):
    return tuple(x * f for x in rgb)


def ring_orbit(ring, arm, parent="BlackHole"):
    sma = RING0 + ring * RING_STEP
    angle = (arm * 360.0 / ARMS + ring * TWIST_DEG) % 360.0
    return dict(parent=parent, sma=sma, ecc=0, inc=round((ring * 7 + arm * 3) % 5 * 0.4, 1),
                mean=round(math.radians(angle), 6))


def orbit_block(o):
    return f"""		Orbit
		{{
			referenceBody = {o['parent']}
			semiMajorAxis = {o['sma']:.0f}
			eccentricity = {o['ecc']}
			inclination = {o['inc']}
			longitudeOfAscendingNode = 0
			argumentOfPeriapsis = 0
			meanAnomalyAtEpoch = {o['mean']}
			epoch = 0
		}}
"""


def star(name, idx, disp, desc, orbit, rgb, radius=None, gm=None, intensity=0.45):
    props = f"\t\t\tsphereOfInfluence = {STAR_SOI:.0f}\n"
    if radius:
        props += f"\t\t\tradius = {radius:.0f}\n"
    if gm:
        props += f"\t\t\tgravParameter = {gm:.0f}\n"
    return f"""	Body
	{{
		name = {name}
		flightGlobalsIndex = {idx}
		Template
		{{
			name = Sun
		}}
		Properties
		{{
			displayName = {disp}
			description = {desc}
{props}		}}
{orbit_block(orbit)}		ScaledVersion
		{{
			type = Star
			Light
			{{
				sunlightColor = {col(rgb)}
				sunlightIntensity = {intensity}
				scaledSunlightColor = {col(rgb)}
				scaledSunlightIntensity = {intensity}
				IVASunColor = {col(rgb)}
				IVASunIntensity = {round(intensity * 0.75, 3)}
				sunLensFlareColor = {col(rgb)}
				givesOffLight = true
				sunAU = 13599840256
			}}
			Material
			{{
				emitColor0 = {col(rgb)}
				emitColor1 = {col(dim(rgb, 0.8))}
			}}
		}}
	}}
"""


def planet(name, idx, disp, desc, template, parent, sma, radius, gee=None, ecc=0.02, inc=0, mean=0, extra=""):
    if gee is None:
        gee = round(radius / 600000, 2)  # as dense as Kerbin: twice as wide = twice the gravity
    return f"""	Body
	{{
		name = {name}
		flightGlobalsIndex = {idx}
		Template
		{{
			name = {template}
		}}
		Properties
		{{
			displayName = {disp}
			description = {desc}
			radius = {radius:.0f}
			geeASL = {gee}
		}}
		Orbit
		{{
			referenceBody = {parent}
			semiMajorAxis = {sma:.0f}
			eccentricity = {ecc}
			inclination = {inc}
			meanAnomalyAtEpoch = {mean}
		}}{extra}
	}}
"""


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", newline="\n") as f:
        f.write(text)


# ---------------------------------------------------------------- the black hole
def black_hole():
    sun_orbit = ring_orbit(6, 0)
    return f"""// The Black Hole at the middle of the galaxy. Every star, including the Sun, orbits it.
// It is a star body that gives off no light: a black ball with a glowing orange rim.
// It weighs as much as 1,000 Suns.
{HEAD}	Body
	{{
		name = BlackHole
		flightGlobalsIndex = 2999
		Template
		{{
			name = Sun
		}}
		Properties
		{{
			displayName = Black Hole
			description = A supermassive black hole at the middle of the galaxy. Every star orbits it. Don't get too close!
			radius = 1000000000
			gravParameter = {BH_GM:.0f}
		}}
		ScaledVersion
		{{
			type = Star
			Light
			{{
				sunlightColor = 0,0,0,1
				sunlightIntensity = 0
				scaledSunlightColor = 0,0,0,1
				scaledSunlightIntensity = 0
				IVASunColor = 0,0,0,1
				IVASunIntensity = 0
				sunLensFlareColor = 0,0,0,1
				givesOffLight = false
				sunAU = 13599840256
			}}
			Material
			{{
				emitColor0 = 0,0,0,1
				emitColor1 = 0.02,0,0.03,1
				sunspotColor = 0,0,0,1
				rimColor = 1,0.45,0.1,1
			}}
		}}
	}}

	// Our Sun now orbits the black hole too. Its planets come along with it.
	@Body[Sun]
	{{
		@Properties
		{{
			sphereOfInfluence = {SUN_SOI:.0f}
		}}
{orbit_block(sun_orbit)}	}}
}}
"""


# ---------------------------------------------------------------- hand-made systems
def handmade():
    files = {}
    files["Ember.cfg"] = ("// Ember: a warm orange star.\n" + HEAD
        + star("Ember", 2001, "Ember", "A warm orange star.", ring_orbit(8, 0), (1, 0.62, 0.32))
        + planet("EmberI", 2002, "Ember I", "A big, hot rocky world close to Ember.", "Moho", "Ember", 12e9, 1000000) + "}\n")
    files["Frostline.cfg"] = ("// Frostline: a cold blue-white star.\n" + HEAD
        + star("Frostline", 2003, "Frostline", "A cold blue-white star.", ring_orbit(4, 0), (0.75, 0.85, 1))
        + planet("Glacier", 2004, "Glacier", "A big icy world.", "Vall", "Frostline", 15e9, 1200000) + "}\n")
    files["Verdant.cfg"] = ("// Verdant: a yellow star with a green world.\n" + HEAD
        + star("Verdant", 2005, "Verdant", "A yellow star with lush green worlds.", ring_orbit(9, 0), (1, 0.93, 0.65))
        + planet("Sprout", 2006, "Sprout", "A huge green world.", "Eve", "Verdant", 18e9, 2000000) + "}\n")
    files["TauCeti.cfg"] = ("""// Tau Ceti system, based on the book Project Hail Mary.
// Book facts used: Tau Ceti is a Sun-like star. Adrian is its third planet: a super-Earth
// with about 1.4 g surface gravity, a thick CO2 + methane atmosphere, pale green from space,
// and the Astrophage homeworld.
// Adrian is 3,000 km across here: 5x Kerbin, so it feels like a real super-Earth.
// Gravity: every planet here is as dense as Kerbin, so bigger means stronger gravity.
// That gives Adrian 5 g, much more than the book's 1.4 g (Liam chose stronger gravity).
// Oceans, land and temperature are not in the book; they come from the Eve template.
""" + HEAD
        + star("TauCeti", 2007, "Tau Ceti", "A Sun-like star about 12 light-years away. It spins faster than our Sun.", ring_orbit(7, 0), (1, 0.97, 0.9))
        + planet("Adrian", 2009, "Adrian", "The Astrophage homeworld. A heavy super-Earth with thick air, as in the book.", "Eve", "TauCeti", 16e9, 3000000,
                 extra="\n\t\tAtmosphere\n\t\t{\n\t\t\toxygen = false\n\t\t\tambientColor = 0.55,0.85,0.6,1\n\t\t}")
        + "}\n")
    files["Tri.cfg"] = ("// Tri: Threeworld's own star system.\n" + HEAD
        + star("Tri", 2010, "Tri", "A small red star all alone, home to Threeworld.", ring_orbit(3, 0), (1, 0.5, 0.35), radius=150000)
        + planet("Threeworld", 2008, "Threeworld", "A big rocky world with its own star.", "Mun", "Tri", 9e9, 800000) + "}\n")
    files["Erid.cfg"] = ("""// 40 Eridani and Erid: Rocky's home system from Project Hail Mary.
// Book facts used: Erid orbits 40 Eridani, an orange star. It has strong gravity (about 2 g)
// and a very thick, hot ammonia atmosphere. Erid is 1,200 km across here, which gives 2 g
// with the same Kerbin-density rule as the other planets.
""" + HEAD
        + star("FortyEridani", 2011, "40 Eridani", "An orange star, home of the Eridians.", ring_orbit(5, 0), (1, 0.7, 0.42))
        + planet("Erid", 2012, "Erid", "Rocky's home world. Heavy gravity and a crushing, hot ammonia sky.", "Eve", "FortyEridani", 11e9, 1200000,
                 extra="\n\t\tAtmosphere\n\t\t{\n\t\t\toxygen = false\n\t\t\tambientColor = 0.8,0.72,0.45,1\n\t\t}")
        + "}\n")
    used = {(6, 0), (8, 0), (4, 0), (9, 0), (7, 0), (3, 0), (5, 0)}
    return files, used


# ---------------------------------------------------------------- 50 random systems
STAR_TYPES = [
    # weight, kind, colour, radius range (m), mass in Suns, light
    (30, "red dwarf", (1, 0.45, 0.3), (8e7, 1.5e8), 0.4, 0.35),
    (25, "orange star", (1, 0.66, 0.36), (1.5e8, 2.4e8), 0.8, 0.42),
    (20, "yellow star", (1, 0.93, 0.66), (2.2e8, 3.0e8), 1.0, 0.45),
    (15, "white star", (0.93, 0.95, 1), (2.8e8, 4.0e8), 1.5, 0.5),
    (10, "blue giant", (0.6, 0.75, 1), (5e8, 9e8), 4.0, 0.6),
]

PLANET_KINDS = {
    # template: (description, radius range km, gas giant?)
    "Moho": ("A scorching rocky world.", (400, 2200), False),
    "Eve": ("A heavy world with thick, crushing air.", (800, 3000), False),
    "Duna": ("A dusty red desert world with thin air.", (400, 2000), False),
    "Laythe": ("An ocean world with islands.", (600, 2400), False),
    "Dres": ("A cratered grey rock.", (250, 1200), False),
    "Tylo": ("A huge airless rocky world.", (600, 2500), False),
    "Ike": ("A dark, rocky little world.", (250, 900), False),
    "Mun": ("A grey world covered in craters.", (300, 1500), False),
    "Vall": ("A frozen world of ice.", (400, 1800), False),
    "Eeloo": ("An icy world far from its star.", (300, 1500), False),
    "Minmus": ("A tiny world made of minty ice.", (150, 600), False),
    "Jool": ("A giant ball of gas. You can't land here!", (4000, 9000), True),
}
SLOTS = [
    (6e9, ["Moho", "Eve", "Duna", "Dres", "Tylo", "Ike", "Mun"]),
    (1.8e10, ["Duna", "Laythe", "Eve", "Jool", "Tylo", "Mun", "Dres"]),
    (4.0e10, ["Jool", "Vall", "Eeloo", "Minmus", "Dres", "Laythe"]),
]

SYL_A = ["Ka", "Zor", "Vel", "Mi", "Tho", "Quin", "Lu", "Ny", "O", "Sel", "Dra", "Vex", "Ul", "Py", "Cae",
         "Bri", "Fen", "Ga", "He", "I", "Ju", "Ke", "Lo", "Ma", "No", "Pa", "Rho", "Sy", "Ta", "Um", "Vo",
         "Wy", "Xa", "Yo", "Ze", "Ar", "Bel", "Cor", "Del", "Ess", "Fal", "Gor", "Hal", "Is", "Jax"]
SYL_B = ["ra", "lo", "ri", "va", "the", "mo", "ne", "ka", "lu", "di", "xo", "sa", "re", "zu", "ti", ""]
SYL_C = ["on", "ar", "is", "ia", "us", "ex", "or", "ani", "eth", "ux", "ion", "ara", "ix", "ea", "um"]
TAKEN = {"Sun", "Kerbol", "Ember", "Frostline", "Verdant", "TauCeti", "Tri", "FortyEridani", "Erid", "Adrian",
         "Moho", "Eve", "Gilly", "Kerbin", "Mun", "Minmus", "Duna", "Ike", "Dres", "Jool", "Laythe", "Vall",
         "Tylo", "Bop", "Pol", "Eeloo", "BlackHole", "Sprout", "Glacier", "Threeworld", "EmberI"}


FIRST_USED = {}


def make_name(rng, used):
    while True:
        first = rng.choice(SYL_A)
        if FIRST_USED.get(first, 0) >= 2:
            continue
        n = first + rng.choice(SYL_B) + rng.choice(SYL_C)
        n = n[0].upper() + n[1:].lower()
        if 4 <= len(n) <= 10 and n not in used:
            used.add(n)
            FIRST_USED[first] = FIRST_USED.get(first, 0) + 1
            return n


def pick(rng, table):
    total = sum(t[0] for t in table)
    r = rng.uniform(0, total)
    for t in table:
        r -= t[0]
        if r <= 0:
            return t
    return table[-1]


def galaxy(used_slots):
    rng = random.Random(4242)
    names = set(TAKEN)
    slots = [(r, a) for r in range(RINGS) for a in range(ARMS) if (r, a) not in used_slots]
    files = {}
    index = 3000
    summary = []
    stars = []
    for ring, arm in slots[:50]:
        weight, kind, rgb, rad, mass, light = pick(rng, STAR_TYPES)
        sname = make_name(rng, names)
        radius = rng.uniform(*rad)
        text = f"// {sname}: {'an' if kind[0] in 'aeiou' else 'a'} {kind} with its planets. Made by tools/make_galaxy.py.\n" + HEAD
        text += star(sname, index, sname, f"{'An' if kind[0] in 'aeiou' else 'A'} {kind} in the galaxy's {('first', 'second', 'third')[arm]} spiral arm.",
                     ring_orbit(ring, arm), rgb, radius=radius, gm=SUN_GM * mass, intensity=light)
        index += 1
        count = rng.choice([1, 2, 2, 2, 3, 3])
        planets = []
        for i in range(count):
            base, choices = SLOTS[i]
            template = rng.choice(choices)
            desc, (rmin, rmax), gas = PLANET_KINDS[template]
            r_km = rng.uniform(rmin, rmax)
            r_m = round(r_km * 1000, -3)
            gee = round(0.8 * r_m / 6.0e6, 2) if gas else None
            letter = "bcd"[i]
            pname = sname + letter.upper()
            sma = base * rng.uniform(0.85, 1.2) * (0.6 if kind == "red dwarf" else 1.0)
            text += planet(pname, index, f"{sname} {letter}", desc, template, sname, sma, r_m, gee=gee,
                           ecc=round(rng.uniform(0, 0.05), 3), inc=round(rng.uniform(0, 3), 1),
                           mean=round(rng.uniform(0, 6.28), 3))
            index += 1
            planets.append(f"{sname} {letter} ({template}, {r_km:.0f} km)")
        stars.append(dict(name=sname, kind=kind, text=text, planets=count))
        summary.append(f"{sname}: {kind}, ring {ring + 1}, arm {arm + 1}: " + ", ".join(planets))

    # Star crashes: three stars get a companion star that slowly spirals in.
    # When they crash (the HailMaryGalaxy plugin does this), the companion vanishes,
    # the main star grows, and two hidden planets appear around it.
    events = ["// Read by the HailMaryGalaxy plugin (Plugins/HailMaryGalaxy.dll).", "HAILMARY_GALAXY", "{"]
    mergers = rng.sample([st for st in stars if st["kind"] != "blue giant"], 3)
    for i, st in enumerate(mergers):
        a = st["name"]
        b = make_name(rng, names)
        st["text"] += star(b, index, b, f"A small star spiralling into {a}. One day they will crash together!",
                           dict(parent=a, sma=1.6e11, ecc=0, inc=0, mean=round(rng.uniform(0, 6.28), 3)),
                           (1, 0.55, 0.35), radius=1.0e8, gm=SUN_GM * 0.5, intensity=0.3).replace(
                               f"sphereOfInfluence = {STAR_SOI:.0f}", "sphereOfInfluence = 40000000000")
        index += 1
        newp = []
        for j, (sma, template) in enumerate([(7.5e10, rng.choice(["Laythe", "Eve", "Duna"])), (1.05e11, "Jool")]):
            desc, (rmin, rmax), gas = PLANET_KINDS[template]
            r_m = round(rng.uniform(rmin, rmax) * 1000, -3)
            letter = "xy"[j]
            pname = a + letter.upper()
            st["text"] += planet(pname, index, f"{a} {letter}", f"Born when {a} and {b} crashed together. " + desc,
                                 template, a, sma, r_m, gee=round(0.8 * r_m / 6.0e6, 2) if gas else None,
                                 ecc=0.01, inc=0, mean=round(rng.uniform(0, 6.28), 3))
            index += 1
            newp.append(pname)
        events += ["\tMERGER", "\t{", f"\t\tprimary = {a}", f"\t\tcompanion = {b}",
                   *[f"\t\tnewPlanet = {p}" for p in newp],
                   f"\t\tstartYears = {0.2 + i * 1.0}", f"\t\tmergeYears = {1.7 + i * 1.0}", "\t}"]
        summary.append(f"{a} has a companion star, {b}, that crashes into it. Then {a} gets planets {a} x and {a} y.")
    for st in stars:
        if st not in mergers:
            events.append(f"\tsupernovaStar = {st['name']}")
    events.append("}")
    for st in stars:
        files[f"{st['name']}.cfg"] = st["text"] + "}\n"
    return files, summary, "\n".join(events) + "\n"


def main():
    for f in os.listdir(GALAXY) if os.path.isdir(GALAXY) else []:
        if f.endswith(".cfg"):
            os.remove(os.path.join(GALAXY, f))
    write(os.path.join(SYSTEMS, "BlackHole.cfg"), black_hole())
    hand, used = handmade()
    for n, t in hand.items():
        write(os.path.join(SYSTEMS, n), t)
    gal, summary, events = galaxy(used)
    for n, t in gal.items():
        write(os.path.join(GALAXY, n), t)
    write(os.path.join(SYSTEMS, "GalaxyEvents.cfg"), events)
    write(os.path.join(ROOT, "GALAXY-LIST.txt"),
          "The 50 random star systems (made by tools/make_galaxy.py)\n\n" + "\n".join(summary) + "\n")
    print(f"{len(gal)} systems, {sum(t.count('Body') for t in gal.values())} bodies")


if __name__ == "__main__":
    main()
