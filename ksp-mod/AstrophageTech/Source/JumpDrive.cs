// Hail Mary Jump Drive
// Adds a toolbar button in flight. Click it, then click a planet, moon or star
// (or "Jump to target") and your ship jumps there right away.
// It uses the same code as KSP's own Alt+F12 "Set Orbit" cheat.

using System;
using System.Collections.Generic;
using System.Reflection;
using KSP.UI.Screens;
using UnityEngine;

[assembly: AssemblyTitle("HailMaryJump")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: KSPAssembly("HailMaryJump", 1, 0)]

namespace HailMaryJump
{
    [KSPAddon(KSPAddon.Startup.Flight, false)]
    public class JumpDriveWindow : MonoBehaviour
    {
        private ApplicationLauncherButton button;
        private bool show;
        private Rect windowRect;
        private Vector2 scroll;
        private int windowId;
        private Texture2D icon;
        private List<KeyValuePair<CelestialBody, int>> places;
        private readonly HashSet<CelestialBody> openSystems = new HashSet<CelestialBody>();
        private bool openedHome;

        // Star distance: about half of Kerbin's distance from the Sun, so the ship doesn't cook.
        private const double StarJumpDistance = 6.8e9;

        public void Start()
        {
            windowId = GetInstanceID();
            windowRect = new Rect(Screen.width - 340, 90, 300, 480);
            GameEvents.onGUIApplicationLauncherReady.Add(AddButton);
            if (ApplicationLauncher.Ready)
            {
                AddButton();
            }
        }

        private void AddButton()
        {
            if (button != null || ApplicationLauncher.Instance == null)
            {
                return;
            }
            if (icon == null)
            {
                icon = MakeIcon();
            }
            button = ApplicationLauncher.Instance.AddModApplication(
                OnButtonOn, OnButtonOff, null, null, null, null,
                ApplicationLauncher.AppScenes.FLIGHT | ApplicationLauncher.AppScenes.MAPVIEW,
                icon);
        }

        private void OnButtonOn()
        {
            show = true;
        }

        private void OnButtonOff()
        {
            show = false;
        }

        public void OnDestroy()
        {
            GameEvents.onGUIApplicationLauncherReady.Remove(AddButton);
            if (button != null && ApplicationLauncher.Instance != null)
            {
                ApplicationLauncher.Instance.RemoveModApplication(button);
            }
            button = null;
        }

        public void OnGUI()
        {
            if (!show)
            {
                return;
            }
            GUI.skin = HighLogic.Skin;
            windowRect = GUILayout.Window(windowId, windowRect, DrawWindow, "Hail Mary Jump Drive");
        }

        private void DrawWindow(int id)
        {
            Vessel ship = FlightGlobals.ActiveVessel;
            if (ship == null)
            {
                GUILayout.Label("No ship to jump.");
                GUI.DragWindow();
                return;
            }

            GUILayout.Label("Click a place to jump there right now.");

            ITargetable target = FlightGlobals.fetch != null ? FlightGlobals.fetch.VesselTarget : null;
            if (target != null)
            {
                if (GUILayout.Button("Jump to target: " + Clean(target.GetDisplayName())))
                {
                    JumpToTarget(ship, target);
                }
            }

            if (places == null)
            {
                places = BuildPlaceList();
            }
            if (!openedHome && ship.mainBody != null)
            {
                openSystems.Add(StarOf(ship.mainBody));
                openedHome = true;
            }

            GUILayout.Label("Click + to see a star's planets.");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (KeyValuePair<CelestialBody, int> place in places)
            {
                CelestialBody body = place.Key;
                if (IsGone(body))
                {
                    continue;
                }
                bool star = IsStar(body);
                if (!star && !openSystems.Contains(StarOf(body)))
                {
                    continue;
                }
                GUILayout.BeginHorizontal();
                if (star)
                {
                    bool open = openSystems.Contains(body);
                    if (GUILayout.Button(open ? "-" : "+", GUILayout.Width(28)))
                    {
                        if (open)
                        {
                            openSystems.Remove(body);
                        }
                        else
                        {
                            openSystems.Add(body);
                        }
                    }
                }
                else
                {
                    GUILayout.Space(place.Value * 18 + 10);
                }
                string label = Clean(body.displayName);
                if (star)
                {
                    label = "* " + label;
                }
                if (GUILayout.Button(label))
                {
                    JumpToBody(ship, body);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndScrollView();

            if (GUILayout.Button("Close"))
            {
                show = false;
                if (button != null)
                {
                    button.SetFalse(false);
                }
            }
            GUI.DragWindow();
        }

        private void JumpToBody(Vessel ship, CelestialBody body)
        {
            if (IsGone(body))
            {
                Message(Clean(body.displayName) + " is gone. It was destroyed!");
                return;
            }
            int index = FlightGlobals.Bodies.IndexOf(body);
            if (index < 0)
            {
                return;
            }

            double sma;
            if (IsStar(body))
            {
                sma = Math.Max(StarJumpDistance, body.Radius * 20.0);
            }
            else
            {
                double altitude = Math.Max(10000.0, body.Radius * 0.1);
                if (body.atmosphere)
                {
                    altitude += body.atmosphereDepth;
                }
                sma = body.Radius + altitude;
            }

            if (!double.IsInfinity(body.sphereOfInfluence) && sma > body.sphereOfInfluence * 0.5)
            {
                sma = body.sphereOfInfluence * 0.5;
            }
            if (sma <= body.Radius * 1.01)
            {
                Message("Can't jump to " + Clean(body.displayName) + ": no safe orbit there.");
                return;
            }

            TimeWarp.SetRate(0, true, true);
            FlightGlobals.fetch.SetShipOrbit(index, 0.0, sma, 0.0, 0.0, 0.0, 0.0, 0.0);
            Message("Jumped to " + Clean(body.displayName) + "!");
        }

        private void JumpToTarget(Vessel ship, ITargetable target)
        {
            CelestialBody targetBody = target as CelestialBody;
            if (targetBody != null)
            {
                JumpToBody(ship, targetBody);
                return;
            }

            Vessel targetShip = target.GetVessel();
            if (targetShip == null || targetShip == ship)
            {
                Message("Pick another ship or a planet as your target first.");
                return;
            }
            if (targetShip.LandedOrSplashed)
            {
                Message(Clean(targetShip.GetDisplayName()) + " is on the ground, so you jump into orbit above it.");
                JumpToBody(ship, targetShip.mainBody);
                return;
            }

            TimeWarp.SetRate(0, true, true);
            // Arrive 300 m away from the target ship, moving at the same speed.
            FlightGlobals.fetch.SetShipOrbitRendezvous(targetShip, new Vector3d(0.0, -300.0, 0.0), Vector3d.zero);
            Message("Jumped next to " + Clean(targetShip.GetDisplayName()) + "!");
        }

        private static bool IsStar(CelestialBody body)
        {
            if (body.isStar)
            {
                return true;
            }
            if (body == FlightGlobals.Bodies[0])
            {
                return true;
            }
            return body.scaledBody != null && body.scaledBody.GetComponent("StarComponent") != null;
        }

        // Bodies destroyed by a supernova or a star crash (Galaxy Pack) get a tiny sphere of influence.
        private static bool IsGone(CelestialBody body)
        {
            return !IsRoot(body) && !double.IsInfinity(body.sphereOfInfluence) && body.sphereOfInfluence < body.Radius * 2.0;
        }

        // The star a body belongs to (the body itself if it is a star).
        private static CelestialBody StarOf(CelestialBody body)
        {
            CelestialBody b = body;
            int guard = 0;
            while (b != null && !IsStar(b) && !IsRoot(b) && guard++ < 20)
            {
                b = b.referenceBody;
            }
            return b ?? body;
        }

        private static bool IsRoot(CelestialBody body)
        {
            return body.orbit == null || body.referenceBody == null || body.referenceBody == body;
        }

        // Every body, with stars first and each planet's moons under it.
        private static List<KeyValuePair<CelestialBody, int>> BuildPlaceList()
        {
            List<KeyValuePair<CelestialBody, int>> list = new List<KeyValuePair<CelestialBody, int>>();
            HashSet<CelestialBody> added = new HashSet<CelestialBody>();
            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (IsRoot(body))
                {
                    AddWithChildren(body, 0, list, added);
                }
            }
            foreach (CelestialBody body in FlightGlobals.Bodies)
            {
                if (!added.Contains(body))
                {
                    added.Add(body);
                    list.Add(new KeyValuePair<CelestialBody, int>(body, 0));
                }
            }
            return list;
        }

        private static void AddWithChildren(CelestialBody body, int depth, List<KeyValuePair<CelestialBody, int>> list, HashSet<CelestialBody> added)
        {
            if (added.Contains(body))
            {
                return;
            }
            added.Add(body);
            list.Add(new KeyValuePair<CelestialBody, int>(body, depth));

            List<CelestialBody> children = new List<CelestialBody>();
            foreach (CelestialBody other in FlightGlobals.Bodies)
            {
                if (other != body && !IsRoot(other) && other.referenceBody == body)
                {
                    children.Add(other);
                }
            }
            // Planets first, then stars, each sorted from closest to farthest.
            children.Sort((a, b) =>
            {
                int starA = IsStar(a) ? 1 : 0;
                int starB = IsStar(b) ? 1 : 0;
                if (starA != starB)
                {
                    return starA.CompareTo(starB);
                }
                return a.orbit.semiMajorAxis.CompareTo(b.orbit.semiMajorAxis);
            });
            foreach (CelestialBody child in children)
            {
                AddWithChildren(child, IsStar(child) ? 0 : depth + 1, list, added);
            }
        }

        private static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "?";
            }
            int hat = name.IndexOf('^');
            return hat > 0 ? name.Substring(0, hat) : name;
        }

        private static void Message(string text)
        {
            ScreenMessages.PostScreenMessage(text, 4f, ScreenMessageStyle.UPPER_CENTER);
        }

        // A glowing orange Astrophage dot with a white sparkle, drawn in code.
        private static Texture2D MakeIcon()
        {
            const int size = 38;
            Texture2D tex = new Texture2D(size, size, TextureFormat.ARGB32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color orange = new Color(1f, 0.45f, 0.1f, 1f);
            Color white = Color.white;
            float c = (size - 1) / 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - c);
                    float dy = Mathf.Abs(y - c);
                    Color color = clear;
                    if (dx * dx + dy * dy <= 16f * 16f)
                    {
                        color = orange;
                    }
                    if (dx + dy * 3f <= 13f || dy + dx * 3f <= 13f)
                    {
                        color = white;
                    }
                    tex.SetPixel(x, y, color);
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
