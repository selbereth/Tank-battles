// Hail Mary Galaxy events for Galaxy Pack.
//
// 1. Supernovas: every so often one of the 50 random stars explodes. You get a warning
//    5 days before. Its planets turn into clouds of asteroids, and every ship in that
//    star system is destroyed. The star shrinks to a tiny white remnant.
// 2. Star crashes: three stars have a small companion star that spirals in. When they
//    crash, the companion vanishes, the main star grows bigger and two new planets appear.
// 3. Eridian ships: Blip-A and Eridian Scout are added to the game once, and every few
//    days they jump to a new planet somewhere in the galaxy.
//
// Which stars can explode and which ones crash is set in Systems/GalaxyEvents.cfg.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

[assembly: AssemblyTitle("HailMaryGalaxy")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssembly("HailMaryGalaxy", 1, 0)]

namespace HailMaryGalaxy
{
    public class Merger
    {
        public string primary;
        public string companion;
        public List<string> newPlanets = new List<string>();
        public double startYears;
        public double mergeYears;
    }

    public static class GalaxyConfig
    {
        public static readonly List<Merger> Mergers = new List<Merger>();
        public static readonly List<string> SupernovaStars = new List<string>();
        private static bool loaded;

        public static void Load()
        {
            if (loaded)
            {
                return;
            }
            loaded = true;
            foreach (ConfigNode node in GameDatabase.Instance.GetConfigNodes("HAILMARY_GALAXY"))
            {
                SupernovaStars.AddRange(node.GetValues("supernovaStar"));
                foreach (ConfigNode m in node.GetNodes("MERGER"))
                {
                    Merger merger = new Merger();
                    merger.primary = m.GetValue("primary");
                    merger.companion = m.GetValue("companion");
                    merger.newPlanets.AddRange(m.GetValues("newPlanet"));
                    double.TryParse(m.GetValue("startYears"), out merger.startYears);
                    double.TryParse(m.GetValue("mergeYears"), out merger.mergeYears);
                    if (!string.IsNullOrEmpty(merger.primary) && !string.IsNullOrEmpty(merger.companion))
                    {
                        Mergers.Add(merger);
                    }
                }
            }
            Debug.Log("[HailMaryGalaxy] " + SupernovaStars.Count + " stars can explode, " + Mergers.Count + " star crashes.");
        }
    }

    // Changes how bodies look: hide them, show them, make them bigger or smaller.
    public static class BodyLook
    {
        private static readonly Dictionary<CelestialBody, Vector3> baseScale = new Dictionary<CelestialBody, Vector3>();
        private static readonly Dictionary<CelestialBody, double> baseSoi = new Dictionary<CelestialBody, double>();
        private static readonly Dictionary<CelestialBody, double> baseSma = new Dictionary<CelestialBody, double>();
        private static readonly Dictionary<CelestialBody, Renderer[]> renderers = new Dictionary<CelestialBody, Renderer[]>();
        private static readonly Dictionary<Material, Color[]> baseColors = new Dictionary<Material, Color[]>();
        public static readonly HashSet<CelestialBody> Hidden = new HashSet<CelestialBody>();
        private static readonly HashSet<CelestialBody> touched = new HashSet<CelestialBody>();

        public static double BaseSma(CelestialBody b)
        {
            double sma;
            if (!baseSma.TryGetValue(b, out sma))
            {
                sma = b.orbit != null ? b.orbit.semiMajorAxis : 0;
                baseSma[b] = sma;
            }
            return sma;
        }

        public static double BaseSoi(CelestialBody b)
        {
            double soi;
            if (!baseSoi.TryGetValue(b, out soi))
            {
                soi = b.sphereOfInfluence;
                baseSoi[b] = soi;
            }
            return soi;
        }

        private static Renderer[] RenderersOf(CelestialBody b)
        {
            Renderer[] list;
            if (!renderers.TryGetValue(b, out list) || list == null)
            {
                list = b.scaledBody != null ? b.scaledBody.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
                renderers[b] = list;
            }
            return list;
        }

        public static void SetScale(CelestialBody b, float factor)
        {
            if (b == null || b.scaledBody == null)
            {
                return;
            }
            Vector3 scale;
            if (!baseScale.TryGetValue(b, out scale))
            {
                scale = b.scaledBody.transform.localScale;
                baseScale[b] = scale;
            }
            touched.Add(b);
            b.scaledBody.transform.localScale = scale * factor;
        }

        // Tint a star's glowing material (used for the white remnant after a supernova).
        public static void Tint(CelestialBody b, Color color)
        {
            foreach (Renderer r in RenderersOf(b))
            {
                if (r == null)
                {
                    continue;
                }
                foreach (Material m in r.materials)
                {
                    if (m == null)
                    {
                        continue;
                    }
                    if (!baseColors.ContainsKey(m))
                    {
                        baseColors[m] = new Color[]
                        {
                            m.HasProperty("_EmitColor0") ? m.GetColor("_EmitColor0") : Color.white,
                            m.HasProperty("_EmitColor1") ? m.GetColor("_EmitColor1") : Color.white
                        };
                    }
                    if (m.HasProperty("_EmitColor0"))
                    {
                        m.SetColor("_EmitColor0", color);
                    }
                    if (m.HasProperty("_EmitColor1"))
                    {
                        m.SetColor("_EmitColor1", color * 0.8f);
                    }
                }
            }
            touched.Add(b);
        }

        public static void Hide(CelestialBody b)
        {
            if (b == null)
            {
                return;
            }
            BaseSoi(b);
            b.sphereOfInfluence = b.Radius * 1.01; // too small for any ship to fly into
            Hidden.Add(b);
            touched.Add(b);
            ApplyHidden(b);
        }

        public static void Show(CelestialBody b)
        {
            if (b == null)
            {
                return;
            }
            if (baseSoi.ContainsKey(b))
            {
                b.sphereOfInfluence = baseSoi[b];
            }
            Hidden.Remove(b);
            foreach (Renderer r in RenderersOf(b))
            {
                if (r != null)
                {
                    r.enabled = true;
                }
            }
            if (b.orbitDriver != null && b.orbitDriver.Renderer != null)
            {
                b.orbitDriver.Renderer.drawMode = OrbitRendererBase.DrawMode.REDRAW_AND_RECALCULATE;
                b.orbitDriver.Renderer.drawIcons = OrbitRendererBase.DrawIcons.ALL;
            }
        }

        public static void ApplyHidden(CelestialBody b)
        {
            foreach (Renderer r in RenderersOf(b))
            {
                if (r != null && r.enabled)
                {
                    r.enabled = false;
                }
            }
            if (b.orbitDriver != null && b.orbitDriver.Renderer != null)
            {
                b.orbitDriver.Renderer.drawMode = OrbitRendererBase.DrawMode.OFF;
                b.orbitDriver.Renderer.drawIcons = OrbitRendererBase.DrawIcons.NONE;
            }
        }

        // Undo everything (used when a different save is loaded).
        public static void ResetAll()
        {
            foreach (CelestialBody b in touched.ToList())
            {
                Show(b);
                if (baseScale.ContainsKey(b) && b.scaledBody != null)
                {
                    b.scaledBody.transform.localScale = baseScale[b];
                }
                if (baseSma.ContainsKey(b) && b.orbit != null)
                {
                    SetCircularSma(b, baseSma[b]);
                }
            }
            foreach (KeyValuePair<Material, Color[]> kv in baseColors)
            {
                if (kv.Key == null)
                {
                    continue;
                }
                if (kv.Key.HasProperty("_EmitColor0"))
                {
                    kv.Key.SetColor("_EmitColor0", kv.Value[0]);
                }
                if (kv.Key.HasProperty("_EmitColor1"))
                {
                    kv.Key.SetColor("_EmitColor1", kv.Value[1]);
                }
            }
            foreach (CelestialBody b in darkStars.ToList())
            {
                SetStarLight(b, true);
            }
            touched.Clear();
            Hidden.Clear();
        }

        // Turn a star's light on or off. Uses Kopernicus's KopernicusStar without linking to it.
        public static void SetStarLight(CelestialBody b, bool on)
        {
            try
            {
                Type starType = null;
                foreach (AssemblyLoader.LoadedAssembly a in AssemblyLoader.loadedAssemblies)
                {
                    starType = a.assembly.GetType("Kopernicus.Components.KopernicusStar");
                    if (starType != null)
                    {
                        break;
                    }
                }
                if (starType == null)
                {
                    return;
                }
                FieldInfo bodiesField = starType.GetField("CelestialBodies", BindingFlags.Public | BindingFlags.Static);
                System.Collections.IDictionary stars = bodiesField != null ? bodiesField.GetValue(null) as System.Collections.IDictionary : null;
                if (stars == null || !stars.Contains(b))
                {
                    return;
                }
                object star = stars[b];
                FieldInfo shifterField = starType.GetField("shifter", BindingFlags.Public | BindingFlags.Instance);
                object shifter = shifterField != null ? shifterField.GetValue(star) : null;
                if (shifter == null)
                {
                    return;
                }
                FieldInfo lightField = shifter.GetType().GetField("givesOffLight", BindingFlags.Public | BindingFlags.Instance);
                if (lightField != null)
                {
                    lightField.SetValue(shifter, on);
                    touched.Add(b);
                    if (on)
                    {
                        darkStars.Remove(b);
                    }
                    else
                    {
                        darkStars.Add(b);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[HailMaryGalaxy] Could not change the light of " + b.bodyName + ": " + e.Message);
            }
        }

        private static readonly HashSet<CelestialBody> darkStars = new HashSet<CelestialBody>();

        // Move a body to a new orbit size without making it jump around its orbit.
        public static void SetCircularSma(CelestialBody b, double sma)
        {
            Orbit o = b.orbit;
            if (o == null || o.referenceBody == null || Math.Abs(o.semiMajorAxis - sma) < 1.0)
            {
                return;
            }
            BaseSma(b);
            double ut = Planetarium.GetUniversalTime();
            double mean = o.meanAnomalyAtEpoch + o.meanMotion * (ut - o.epoch);
            mean = mean % (Math.PI * 2.0);
            o.SetOrbit(o.inclination, o.eccentricity, sma, o.LAN, o.argumentOfPeriapsis, mean, ut, o.referenceBody);
            touched.Add(b);
        }
    }

    public static class Galaxy
    {
        public static bool IsStar(CelestialBody body)
        {
            if (body == null)
            {
                return false;
            }
            if (body.isStar || body == FlightGlobals.Bodies[0])
            {
                return true;
            }
            return body.scaledBody != null && body.scaledBody.GetComponent("StarComponent") != null;
        }

        public static CelestialBody StarOf(CelestialBody body)
        {
            CelestialBody b = body;
            int guard = 0;
            while (b != null && !IsStar(b) && b.referenceBody != null && b.referenceBody != b && guard++ < 20)
            {
                b = b.referenceBody;
            }
            return b;
        }

        public static double SafeSma(CelestialBody body)
        {
            double altitude = Math.Max(10000.0, body.Radius * 0.1);
            if (body.atmosphere)
            {
                altitude += body.atmosphereDepth;
            }
            double sma = body.Radius + altitude;
            if (!double.IsInfinity(body.sphereOfInfluence) && sma > body.sphereOfInfluence * 0.5)
            {
                sma = body.sphereOfInfluence * 0.5;
            }
            return sma;
        }

        public static void Message(string text, Color color, float seconds = 8f)
        {
            ScreenMessages.PostScreenMessage(text, seconds, ScreenMessageStyle.UPPER_CENTER, color);
            Debug.Log("[HailMaryGalaxy] " + text);
        }

        public static void StopWarp()
        {
            if (TimeWarp.fetch != null && TimeWarp.CurrentRateIndex > 0)
            {
                TimeWarp.SetRate(0, true, true);
            }
        }

        public static bool HasPart(Vessel v, string partName)
        {
            if (v.loaded && v.parts != null)
            {
                return v.parts.Any(p => p != null && p.partInfo != null && p.partInfo.name == partName);
            }
            return v.protoVessel != null && v.protoVessel.protoPartSnapshots.Any(p => p.partName == partName);
        }

        public static void Kill(Vessel v)
        {
            if (v == null || v.state == Vessel.State.DEAD)
            {
                return;
            }
            if (v.loaded)
            {
                foreach (Part p in v.parts.ToArray())
                {
                    if (p != null)
                    {
                        p.explode();
                    }
                }
                return;
            }
            foreach (ProtoCrewMember crew in v.GetVesselCrew().ToList())
            {
                crew.rosterStatus = ProtoCrewMember.RosterStatus.Dead;
            }
            if (HighLogic.CurrentGame != null && v.protoVessel != null)
            {
                HighLogic.CurrentGame.flightState.protoVessels.Remove(v.protoVessel);
            }
            v.Die();
        }

        // Put an unloaded ship into a circular orbit around a body.
        public static void MoveShip(Vessel v, CelestialBody body, System.Random rng)
        {
            CelestialBody old = v.orbit.referenceBody;
            double ut = Planetarium.GetUniversalTime();
            v.orbit.SetOrbit(rng.NextDouble() * 5.0, 0.0, SafeSma(body) * (1.0 + rng.NextDouble() * 0.5),
                rng.NextDouble() * 360.0, 0.0, rng.NextDouble() * Math.PI * 2.0, ut, body);
            v.orbitDriver.updateFromParameters();
            if (v.protoVessel != null)
            {
                v.protoVessel.orbitSnapShot = new OrbitSnapshot(v.orbit);
            }
            if (old != body)
            {
                GameEvents.onVesselSOIChanged.Fire(new GameEvents.HostedFromToAction<Vessel, CelestialBody>(v, old, body));
            }
        }
    }

    // Runs in the Space Center, Tracking Station and in flight. Saves its state in the save file.
    [KSPScenario(ScenarioCreationOptions.AddToAllGames, GameScenes.SPACECENTER, GameScenes.TRACKSTATION, GameScenes.FLIGHT)]
    public class GalaxyEvents : ScenarioModule
    {
        private const double Day = 21600.0;
        private const double Year = 9203545.0;
        private const int MaxSupernovas = 15;
        private static readonly string[] EridianParts = { "blipA", "eridianScout" };

        private double firstSeenUT = -1;
        private double nextSupernovaUT = -1;
        private string warnedStar = "";
        private double nextWanderUT = -1;
        private bool eridiansSpawned;
        private readonly List<string> exploded = new List<string>();
        private readonly HashSet<string> mergeWarned = new HashSet<string>();

        private readonly System.Random rng = new System.Random();
        private bool applied;
        private readonly HashSet<string> mergedDone = new HashSet<string>();
        private float nextHideFrame;
        private bool failed;

        private class Flash
        {
            public CelestialBody body;
            public float start;
            public float from;
            public float peak;
            public float to;
            public float seconds;
        }
        private readonly List<Flash> flashes = new List<Flash>();

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
            node.TryGetValue("firstSeenUT", ref firstSeenUT);
            node.TryGetValue("nextSupernovaUT", ref nextSupernovaUT);
            node.TryGetValue("warnedStar", ref warnedStar);
            node.TryGetValue("nextWanderUT", ref nextWanderUT);
            node.TryGetValue("eridiansSpawned", ref eridiansSpawned);
            exploded.Clear();
            exploded.AddRange(node.GetValues("exploded"));
            mergeWarned.Clear();
            foreach (string s in node.GetValues("mergeWarned"))
            {
                mergeWarned.Add(s);
            }
            if (warnedStar == null)
            {
                warnedStar = "";
            }
        }

        public override void OnSave(ConfigNode node)
        {
            base.OnSave(node);
            node.SetValue("firstSeenUT", firstSeenUT, true);
            node.SetValue("nextSupernovaUT", nextSupernovaUT, true);
            node.SetValue("warnedStar", warnedStar ?? "", true);
            node.SetValue("nextWanderUT", nextWanderUT, true);
            node.SetValue("eridiansSpawned", eridiansSpawned, true);
            foreach (string s in exploded)
            {
                node.AddValue("exploded", s);
            }
            foreach (string s in mergeWarned)
            {
                node.AddValue("mergeWarned", s);
            }
        }

        public void Update()
        {
            if (failed || FlightGlobals.Bodies == null || FlightGlobals.Bodies.Count == 0 || HighLogic.CurrentGame == null)
            {
                return;
            }
            if (HighLogic.LoadedSceneIsFlight && !FlightGlobals.ready)
            {
                return;
            }
            try
            {
                GalaxyConfig.Load();
                double ut = Planetarium.GetUniversalTime();
                if (!applied)
                {
                    // Bring the galaxy to how it should look in this save.
                    BodyLook.ResetAll();
                    if (firstSeenUT < 0)
                    {
                        firstSeenUT = ut;
                        nextSupernovaUT = ut + (120 + rng.NextDouble() * 180) * Day;
                        nextWanderUT = ut + (5 + rng.NextDouble() * 10) * Day;
                    }
                    foreach (string name in exploded)
                    {
                        Explode(FlightGlobals.GetBodyByName(name), false);
                    }
                    applied = true;
                }

                UpdateMergers(ut);
                UpdateSupernova(ut);
                if (!eridiansSpawned)
                {
                    SpawnEridians();
                }
                UpdateWander(ut);
                UpdateFlashes();
            }
            catch (Exception e)
            {
                failed = true;
                Debug.LogError("[HailMaryGalaxy] Stopped after an error: " + e);
            }
        }

        public void LateUpdate()
        {
            // Keep hidden bodies hidden, in case something turns their look back on.
            if (Time.frameCount < nextHideFrame)
            {
                return;
            }
            nextHideFrame = Time.frameCount + 10;
            foreach (CelestialBody b in BodyLook.Hidden)
            {
                BodyLook.ApplyHidden(b);
            }
        }

        // ------------------------------------------------------------ star crashes
        private void UpdateMergers(double ut)
        {
            foreach (Merger m in GalaxyConfig.Mergers)
            {
                CelestialBody a = FlightGlobals.GetBodyByName(m.primary);
                CelestialBody b = FlightGlobals.GetBodyByName(m.companion);
                if (a == null || b == null || b.orbit == null)
                {
                    continue;
                }
                double start = firstSeenUT + m.startYears * Year;
                double end = firstSeenUT + m.mergeYears * Year;
                double sma0 = BodyLook.BaseSma(b);
                double soi0 = BodyLook.BaseSoi(b);

                if (ut >= end)
                {
                    if (mergedDone.Contains(m.companion))
                    {
                        continue;
                    }
                    mergedDone.Add(m.companion);
                    bool live = mergeWarned.Contains(m.companion + "!done") == false && applied;
                    BodyLook.SetCircularSma(b, a.Radius * 0.3);
                    foreach (Vessel v in FlightGlobals.Vessels.ToList())
                    {
                        if (v != null && v.vesselType != VesselType.SpaceObject && v.mainBody == b)
                        {
                            Galaxy.Kill(v);
                        }
                    }
                    BodyLook.Hide(b);
                    BodyLook.SetStarLight(b, false);
                    foreach (string p in m.newPlanets)
                    {
                        BodyLook.Show(FlightGlobals.GetBodyByName(p));
                    }
                    if (live && !mergeWarned.Contains(m.companion + "!done"))
                    {
                        mergeWarned.Add(m.companion + "!done");
                        Galaxy.StopWarp();
                        Galaxy.Message("CRASH! " + Clean(b) + " smashed into " + Clean(a) + "! " + Clean(a) +
                                       " is bigger now and has two new planets!", new Color(1f, 0.7f, 0.2f), 12f);
                        flashes.Add(new Flash { body = a, start = Time.realtimeSinceStartup, from = 1f, peak = 4f, to = 1.5f, seconds = 5f });
                    }
                    else
                    {
                        BodyLook.SetScale(a, 1.5f);
                    }
                    continue;
                }

                // Not crashed yet: the new planets don't exist yet.
                foreach (string p in m.newPlanets)
                {
                    CelestialBody pb = FlightGlobals.GetBodyByName(p);
                    if (pb != null && !BodyLook.Hidden.Contains(pb))
                    {
                        BodyLook.Hide(pb);
                    }
                }
                if (ut <= start)
                {
                    continue;
                }
                // Spiral in: slow at first, then faster and faster.
                double f = (ut - start) / (end - start);
                double sma = Math.Max(a.Radius * 3.0, sma0 * Math.Pow(1.0 - f, 0.25));
                if (Math.Abs(b.orbit.semiMajorAxis - sma) > sma * 0.0005)
                {
                    BodyLook.SetCircularSma(b, sma);
                    b.sphereOfInfluence = Math.Min(soi0, sma * 0.25);
                }
                if (f > 0.9 && !mergeWarned.Contains(m.companion))
                {
                    mergeWarned.Add(m.companion);
                    Galaxy.StopWarp();
                    Galaxy.Message("Look out! " + Clean(b) + " is about to crash into " + Clean(a) + "!", new Color(1f, 0.8f, 0.3f), 10f);
                }
            }
        }

        // ------------------------------------------------------------ supernovas
        private void UpdateSupernova(double ut)
        {
            if (exploded.Count >= MaxSupernovas || nextSupernovaUT < 0)
            {
                return;
            }
            if (string.IsNullOrEmpty(warnedStar) && ut >= nextSupernovaUT - 5 * Day)
            {
                List<string> choices = GalaxyConfig.SupernovaStars
                    .Where(n => !exploded.Contains(n) && FlightGlobals.GetBodyByName(n) != null).ToList();
                if (choices.Count == 0)
                {
                    nextSupernovaUT = -1;
                    return;
                }
                warnedStar = choices[rng.Next(choices.Count)];
                if (nextSupernovaUT < ut + Day)
                {
                    nextSupernovaUT = ut + 5 * Day;
                }
                Galaxy.StopWarp();
                Galaxy.Message("WARNING! The star " + Clean(FlightGlobals.GetBodyByName(warnedStar)) +
                               " will explode in 5 days! Get your ships out of there!", Color.red, 12f);
            }
            if (!string.IsNullOrEmpty(warnedStar) && ut >= nextSupernovaUT)
            {
                CelestialBody star = FlightGlobals.GetBodyByName(warnedStar);
                exploded.Add(warnedStar);
                warnedStar = "";
                nextSupernovaUT = ut + (300 + rng.NextDouble() * 600) * Day;
                if (star != null)
                {
                    Explode(star, true);
                }
            }
        }

        private void Explode(CelestialBody star, bool live)
        {
            if (star == null)
            {
                return;
            }
            List<CelestialBody> planets = FlightGlobals.Bodies
                .Where(b => b != star && b.referenceBody != b && Galaxy.StarOf(b) == star).ToList();
            int destroyed = 0;
            if (live)
            {
                foreach (Vessel v in FlightGlobals.Vessels.ToList())
                {
                    if (v == null || v.vesselType == VesselType.SpaceObject || v.mainBody == null)
                    {
                        continue;
                    }
                    if (Galaxy.StarOf(v.mainBody) == star)
                    {
                        Galaxy.Kill(v);
                        destroyed++;
                    }
                }
                foreach (CelestialBody p in planets)
                {
                    SpawnRubble(p, star);
                }
            }
            foreach (CelestialBody p in planets)
            {
                BodyLook.Hide(p);
            }
            BodyLook.Tint(star, new Color(0.85f, 0.9f, 1f));
            if (live)
            {
                Galaxy.StopWarp();
                string text = "SUPERNOVA! " + Clean(star) + " exploded! Its planets broke into asteroids.";
                if (destroyed > 0)
                {
                    text += " " + destroyed + (destroyed == 1 ? " ship was" : " ships were") + " destroyed!";
                }
                Galaxy.Message(text, new Color(1f, 0.4f, 0.2f), 12f);
                flashes.Add(new Flash { body = star, start = Time.realtimeSinceStartup, from = 1f, peak = 10f, to = 0.15f, seconds = 6f });
            }
            else
            {
                BodyLook.SetScale(star, 0.15f);
            }
        }

        private void SpawnRubble(CelestialBody planet, CelestialBody star)
        {
            if (planet.orbit == null || planet.referenceBody != star)
            {
                return; // only planets that orbit the star directly leave a rubble ring
            }
            double ut = Planetarium.GetUniversalTime();
            for (int i = 0; i < 3; i++)
            {
                Orbit o = new Orbit(planet.orbit.inclination + rng.NextDouble() * 2.0 - 1.0,
                    Math.Min(0.2, planet.orbit.eccentricity + rng.NextDouble() * 0.05),
                    planet.orbit.semiMajorAxis * (0.97 + rng.NextDouble() * 0.06),
                    planet.orbit.LAN, planet.orbit.argumentOfPeriapsis,
                    rng.NextDouble() * Math.PI * 2.0, ut, star);
                uint seed = (uint)rng.Next(1, int.MaxValue);
                ConfigNode node = ProtoVessel.CreateVesselNode(Clean(planet) + " rubble " + (i + 1), VesselType.SpaceObject, o, 0,
                    new ConfigNode[] { ProtoVessel.CreatePartNode("PotatoRoid", seed) },
                    new ConfigNode("ACTIONGROUPS"),
                    ProtoVessel.CreateDiscoveryNode(DiscoveryLevels.Owned, UntrackedObjectClass.E, double.PositiveInfinity, double.PositiveInfinity));
                HighLogic.CurrentGame.AddVessel(node);
            }
        }

        // ------------------------------------------------------------ Eridian ships
        private List<Vessel> EridianShips()
        {
            return FlightGlobals.Vessels.Where(v => v != null && v.state != Vessel.State.DEAD &&
                EridianParts.Any(p => Galaxy.HasPart(v, p))).ToList();
        }

        private void SpawnEridians()
        {
            eridiansSpawned = true;
            if (EridianShips().Count > 0)
            {
                return;
            }
            SpawnShip("blipA", "Blip-A", "Erid");
            SpawnShip("eridianScout", "Eridian Scout", "Adrian");
            Galaxy.Message("Two Eridian ships are now flying around the galaxy! Find them in the Tracking Station.", new Color(0.6f, 0.9f, 1f), 10f);
        }

        private void SpawnShip(string partName, string shipName, string homeName)
        {
            if (PartLoader.getPartInfoByName(partName) == null)
            {
                return; // Astrophage Tech isn't installed
            }
            CelestialBody home = FlightGlobals.GetBodyByName(homeName) ?? RandomPlanet();
            if (home == null)
            {
                return;
            }
            Orbit o = new Orbit(rng.NextDouble() * 5.0, 0.0, Galaxy.SafeSma(home) * 1.3, rng.NextDouble() * 360.0, 0.0,
                rng.NextDouble() * Math.PI * 2.0, Planetarium.GetUniversalTime(), home);
            uint id = ShipConstruction.GetUniqueFlightID(HighLogic.CurrentGame.flightState);
            ConfigNode node = ProtoVessel.CreateVesselNode(shipName, VesselType.Ship, o, 0,
                new ConfigNode[] { ProtoVessel.CreatePartNode(partName, id) },
                ProtoVessel.CreateDiscoveryNode(DiscoveryLevels.Owned, UntrackedObjectClass.A, double.PositiveInfinity, double.PositiveInfinity));
            HighLogic.CurrentGame.AddVessel(node);
        }

        private CelestialBody RandomPlanet()
        {
            List<CelestialBody> planets = FlightGlobals.Bodies.Where(b => !Galaxy.IsStar(b) && !BodyLook.Hidden.Contains(b)
                && b.referenceBody != null && b.referenceBody != b).ToList();
            return planets.Count > 0 ? planets[rng.Next(planets.Count)] : null;
        }

        private void UpdateWander(double ut)
        {
            if (nextWanderUT < 0 || ut < nextWanderUT)
            {
                return;
            }
            nextWanderUT = ut + (10 + rng.NextDouble() * 20) * Day;
            foreach (Vessel v in EridianShips())
            {
                if (v.loaded || v == FlightGlobals.ActiveVessel || v.LandedOrSplashed ||
                    v.situation == Vessel.Situations.PRELAUNCH)
                {
                    continue;
                }
                CelestialBody to = RandomPlanet();
                if (to == null)
                {
                    continue;
                }
                Galaxy.MoveShip(v, to, rng);
                ScreenMessages.PostScreenMessage(v.GetDisplayName() + " flew off to " + Clean(to) + ".", 5f, ScreenMessageStyle.UPPER_LEFT);
            }
        }

        // ------------------------------------------------------------ flashes
        private void UpdateFlashes()
        {
            for (int i = flashes.Count - 1; i >= 0; i--)
            {
                Flash f = flashes[i];
                float t = (Time.realtimeSinceStartup - f.start) / f.seconds;
                float factor;
                if (t >= 1f)
                {
                    factor = f.to;
                    flashes.RemoveAt(i);
                }
                else if (t < 0.3f)
                {
                    factor = Mathf.Lerp(f.from, f.peak, t / 0.3f);
                }
                else
                {
                    factor = Mathf.Lerp(f.peak, f.to, (t - 0.3f) / 0.7f);
                }
                BodyLook.SetScale(f.body, factor);
            }
        }

        private static string Clean(CelestialBody b)
        {
            if (b == null)
            {
                return "?";
            }
            string name = b.displayName ?? b.bodyName;
            int hat = name.IndexOf('^');
            return hat > 0 ? name.Substring(0, hat) : name;
        }
    }
}
