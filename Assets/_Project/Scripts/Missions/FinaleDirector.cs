using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.UI;
using Riddler.Util;
using Riddler.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Riddler.Missions
{
    /// <summary>
    /// Mission 25 - THE LAST QUESTION. Straight after the rooftop confrontation.
    /// The Riddler's bombs go off across Karachi every three seconds. A ten-minute countdown starts
    /// in the centre of the screen and settles in the top right. The detective rides a motorbike down
    /// the Saddar main road to the Traffic Control Centre and must open the detonator network's three
    /// locks before the clock runs out.
    ///   Lose: the city is destroyed, the detective and Bilal die, the Riddler dies laughing with the
    ///         memory of his son - then the YOU LOST panel (the run ends: permadeath).
    ///   Win:  the detective remembers his daughter, the Riddler breaks down and is jailed, the city
    ///         gives the detective a standing ovation, the Riddler's last warning in his cell - then
    ///         Director Malik's epilogue.
    /// </summary>
    public class FinaleDirector : MonoBehaviour
    {
        public const float TimeLimit = 600f, BombEvery = 3f, WrongAnswerPenalty = 30f, HintCost = 15f;
        const float GoalX = -106f;

        enum Phase { Intro, Ride, Arrive, Task, Won, Lost }
        Phase phase = Phase.Intro;

        GameManager gm;
        Transform world;
        CityBlock city;
        Rooftop roof;
        Camera camC;
        CinematicCamera cam;
        CineKit kit;
        CinematicRunner runner;
        HumanoidRig det, riddler, officer;
        Bike bike;
        Countdown countdown;
        DetonatorConsole console;
        FinaleFX fx;
        AudioSource radio, narrator, alarm, rainLoop;
        readonly List<Light> roomLights = new List<Light>();
        readonly List<Transform> buildings = new List<Transform>();

        public float TimeLeft { get; private set; } = TimeLimit;
        bool clockRunning, bombing;
        float bombTimer = 1.0f, nextTaunt = 22f, rideTime;
        int taunts;

        // set positions
        Vector3 bikeStart = new Vector3(96f, 0f, 0f);
        Vector3 tccDoor;                                   // Traffic Control Centre entrance
        Transform roomRoot, jailRoot, parkRoot, haniaRoot;
        Vector3 consoleSpot, monitorWall, cellInside, cellDoorPos, corridorSpot;
        Transform cellDoor;

        void Start()
        {
            gm = GameManager.Instance;
            gm.CinematicPreviewRequested = false;
            gm.Fader.Set(1f);
            InputLock.Reset();
            InputLock.GameplayCursor = true;
            InputLock.ApplyCursor();

            world = new GameObject("World").transform;
            Atmosphere.Setup(LightPreset.RainyNight, world);
            var q = gm.Settings.quality;
            city = CityBuilder.Build(world, q);
            foreach (Transform t in city.staticRoot) if (t.name == "Building") buildings.Add(t);
            BuildControlCentre();
            BuildControlRoom(new Vector3(0, 0, -600));
            BuildJail(new Vector3(600, 0, 0));
            BuildMemories(new Vector3(-600, 0, 0));
            var roofParent = new GameObject("Rooftop (finale)").transform;
            roofParent.SetParent(world, false); roofParent.position = new Vector3(0, 0, 900);
            roof = RooftopBuilder.Build(roofParent);

            camC = Atmosphere.CreateCamera(null, bikeStart + new Vector3(6, 3, -6), Vector3.zero);
            cam = camC.gameObject.AddComponent<CinematicCamera>();
            kit = new CineKit(this, cam);
            runner = gameObject.AddComponent<CinematicRunner>();
            RainFX.Create(camC.transform, q == QualityTier.Low ? 1200 : q == QualityTier.Medium ? 2200 : 3200, world);

            radio = camC.gameObject.AddComponent<AudioSource>();
            radio.spatialBlend = 0f; radio.playOnAwake = false;
            var hp = camC.gameObject.AddComponent<AudioHighPassFilter>(); hp.cutoffFrequency = 450f;
            var dist = camC.gameObject.AddComponent<AudioDistortionFilter>(); dist.distortionLevel = 0.35f;
            var narrGo = new GameObject("Narrator"); narrGo.transform.SetParent(transform, false);
            narrator = narrGo.AddComponent<AudioSource>(); narrator.spatialBlend = 0f; narrator.playOnAwake = false;

            rainLoop = AudioManager.Instance.PlayLoop("rain", 0.5f);

            det = CineKit.Actor(CharacterCatalog.Detective(), world, bikeStart + new Vector3(1.6f, 0, 1.2f), -90f);
            officer = CineKit.Actor(CharacterCatalog.Officer(), world, roof.officerMark.position, 180f);
            riddler = CineKit.Actor(CharacterCatalog.Riddler(false), world, roof.riddlerMark.position, 180f);
            var rA = CineKit.Anim(riddler); rA.gesture = Gesture.Restrained;
            var oA = CineKit.Anim(officer); oA.gesture = Gesture.Reach; oA.lookTarget = riddler.head;

            bike = Bike.Build(world, bikeStart, -90f);
            bike.gameObject.tag = "Player";   // traffic brakes and honks for the bike, as it does for the player on foot
            bike.cam = camC;
            countdown = Countdown.Create();
            fx = FinaleFX.Create();

            runner.Play(Intro(), StartRide, null);
        }

        // ================================================================== clock & bombs

        void Update()
        {
            if (clockRunning)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                countdown.Set(TimeLeft);
                if (TimeLeft <= 0f) { Lose(); return; }
            }
            if (bombing)
            {
                bombTimer -= Time.deltaTime;
                if (bombTimer <= 0f) { bombTimer += BombEvery; Bomb(); }
            }
            if (phase == Phase.Ride)
            {
                rideTime += Time.deltaTime;
                fx.SetObjective($"REACH THE TRAFFIC CONTROL CENTRE   {Mathf.Max(0, bike.transform.position.x - GoalX):0} m", true);
                if (rideTime > nextTaunt && taunts < 2 && !radio.isPlaying)
                {
                    StartCoroutine(DialoguePlayer.SayFrom(taunts == 0 ? "FN_R02" : "FN_R03", radio));
                    taunts++; nextTaunt += 25f;
                }
                if (bike.transform.position.x <= GoalX) Arrive();
            }
        }

        /// <summary>One of the Riddler's bombs. Visible from the street; felt and heard from inside.</summary>
        void Bomb()
        {
            if (phase == Phase.Task || phase == Phase.Arrive && roomRoot && Vector3.Distance(camC.transform.position, roomRoot.position) < 40f)
            {
                // inside the control room: the building shakes, the lights stutter
                AudioManager.Instance.Play2D("explosion", 0.35f, Random.Range(0.6f, 0.75f));
                StartCoroutine(FlickerRoom(0.5f));
                console?.Shake();
                console?.Log($"BLAST DETECTED - SECTOR {Random.Range(1, 40):00}");
                return;
            }
            Vector3 c = bike ? bike.transform.position : bikeStart;
            if (Random.value < 0.3f)
            {
                // a tower beyond the street, high over the skyline
                float side = Random.value < 0.5f ? -1f : 1f;
                Blast(new Vector3(c.x - Random.Range(20f, 120f), Random.Range(26f, 45f), side * Random.Range(45f, 90f)), Random.Range(0.9f, 1.3f), 14f);
                return;
            }
            // a building along the road, mostly ahead of the bike (it rides toward -x): the blast bursts out of its front
            var near = buildings.Where(b => b.position.x < c.x + 20f && b.position.x > c.x - 80f).ToList();
            if (near.Count == 0) near = buildings;
            if (near.Count == 0) return;
            var bld = near[Random.Range(0, near.Count)];
            var bounds = Bounds(bld);
            float face = Mathf.Sign(bld.position.z) * (Mathf.Abs(bld.position.z) - 0.8f);
            var pos = new Vector3(Random.Range(bounds.min.x + 2f, bounds.max.x - 2f), Random.Range(4f, Mathf.Max(5f, bounds.max.y - 2f)), face);
            Blast(pos, Random.Range(0.3f, 0.45f), 14f);
            StartCoroutine(Scorch(pos, Mathf.Sign(bld.position.z)));
        }

        void Blast(Vector3 pos, float scale, float lifetime)
        {
            ExplosionFX.Spawn(pos, this, camC.transform, scale, lifetime);
            float d = Vector3.Distance(pos, camC.transform.position);
            StartCoroutine(Boom(pos, d));
            float shake = Mathf.Clamp01(1f - d / 140f);
            if (bike && bike.cameraActive) bike.Shake(0.6f * shake * scale * 2f);
            else cam.Shake(1.6f * shake, 1.2f);
        }

        IEnumerator Boom(Vector3 pos, float distance)
        {
            yield return new WaitForSeconds(Mathf.Min(1.2f, distance / 340f));   // sound arrives late
            AudioManager.Play3D("explosion", pos, 1f, 25f, 600f, Random.Range(0.8f, 1.05f));
            if (distance < 60f) AudioManager.Instance.Play2D("glass", 0.2f, Random.Range(0.85f, 1.1f));
        }

        IEnumerator FlickerRoom(float time)
        {
            var baseI = roomLights.Select(l => l ? l.intensity : 0f).ToArray();
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                for (int i = 0; i < roomLights.Count; i++) if (roomLights[i]) roomLights[i].intensity = baseI[i] * (Random.value < 0.5f ? 0.15f : 1f);
                yield return null;
            }
            for (int i = 0; i < roomLights.Count; i++) if (roomLights[i]) roomLights[i].intensity = baseI[i];
        }

        // ================================================================== intro

        IEnumerator Intro()
        {
            var dA = CineKit.Anim(det);
            dA.expression = Expression.Determined;
            Atmosphere.CinematicDof(true);
            AudioManager.Instance.PlayMusic("music_suspense", 0.55f);
            Vector3 eye = det.EyePoint;
            cam.Move(bikeStart + new Vector3(-10f, 1.2f, -6f), eye, bikeStart + new Vector3(-4.5f, 1.5f, -3.2f), eye, 6f, 46f, 36f);
            StartCoroutine(gm.Fader.FadeTo(0f, 1.2f));
            yield return new WaitForSeconds(1.3f);
            // the first bomb - over the rooftops ahead
            Blast(new Vector3(60f, 14f, 22f), 0.6f, 14f);
            dA.lookPoint = new Vector3(60f, 14f, 22f);
            yield return new WaitForSeconds(1.6f);
            // the countdown appears in the centre, and the clock starts
            countdown.Show(TimeLimit);
            clockRunning = true; bombing = true; bombTimer = BombEvery;
            StartCoroutine(DialoguePlayer.SayFrom("FN_R01", radio));
            kit.Close(det, 0.9f, 25f, 0f, 32f);
            yield return new WaitForSeconds(2.2f);
            // he runs to the bike and swings on
            dA.lookPoint = null;
            yield return CineKit.Walk(det, 3.2f, bike.transform.position + bike.transform.right * 0.6f);
            Mount();
            cam.Cut(bike.transform.position + bike.transform.forward * 3.5f + bike.transform.right * -4.5f + Vector3.up * 1.4f, bike.transform.position + bike.transform.forward * 9f + Vector3.up * 3.5f, 50f);
            AudioManager.Play3D("door", bike.transform.position, 0.3f, 2f, 20f, 1.6f);
            while (radio.isPlaying) yield return null;
            yield return new WaitForSeconds(0.3f);
        }

        void Mount()
        {
            det.transform.SetParent(bike.seat, false);
            det.transform.localPosition = new Vector3(0, -0.48f, -0.08f);
            det.transform.localRotation = Quaternion.identity;
            var dA = CineKit.Anim(det);
            dA.sitting = true; dA.gesture = Gesture.Ride; dA.lookPoint = null; dA.lookTarget = null;
        }

        void StartRide()
        {
            if (phase != Phase.Intro) return;
            if (det.transform.parent != bike.seat) Mount();
            if (!clockRunning) { countdown.Show(TimeLimit); clockRunning = true; bombing = true; bombTimer = BombEvery; }
            countdown.ToCorner();
            Atmosphere.CinematicDof(false);
            cam.enabled = false;
            bike.controllable = true; bike.cameraActive = true;
            phase = Phase.Ride;
            AudioManager.Instance.PlayMusic("music_suspense", 0.7f);
            fx.Controls(true);
        }

        // ================================================================== arrival & the console

        void Arrive()
        {
            phase = Phase.Arrive;
            bike.controllable = false;
            fx.SetObjective("", false); fx.Controls(false);
            cam.enabled = true;
            runner.Play(ArriveScript(), OpenConsole, null);
        }

        IEnumerator ArriveScript()
        {
            bike.cameraActive = false;
            Atmosphere.CinematicDof(true);
            var dA = CineKit.Anim(det);
            // the Control Centre fills the frame as the bike pulls up to it
            var bp = bike.transform.position; bp.z = Mathf.Clamp(bp.z, -4f, 0f); bike.transform.position = bp;
            cam.Cut(new Vector3(-95f, 2.0f, 7.5f), new Vector3(-117f, 3.5f, -1.5f), 50f);
            yield return bike.Brake(1.4f);
            bike.EngineOff();
            det.transform.SetParent(world, true);
            det.transform.rotation = Quaternion.Euler(0, -90, 0);
            Vector3 p = det.transform.position; p.y = 0; det.transform.position = p;
            dA.sitting = false; dA.gesture = Gesture.None; dA.expression = Expression.Determined;
            yield return new WaitForSeconds(0.4f);
            yield return CineKit.Walk(det, 4.6f, tccDoor);
            AudioManager.Play3D("door", tccDoor, 0.8f, 2f, 30f);
            yield return gm.Fader.FadeTo(1f, 0.4f);
            // inside: the control room
            det.transform.position = consoleSpot - Vector3.forward * 1.6f;
            CineKit.Face(det, monitorWall);
            AudioManager.Instance.SetMusicLevel(0.4f);
            cam.Cut(consoleSpot + new Vector3(-2.2f, 1.6f, -2.6f), det.EyePoint + Vector3.forward * 1.5f, 44f);
            StartCoroutine(gm.Fader.FadeTo(0f, 0.5f));
            yield return CineKit.Walk(det, 2.4f, consoleSpot);
            CineKit.Face(det, monitorWall);
            dA.lookPoint = monitorWall; dA.gesture = Gesture.Reach;
            kit.Close(det, 0.85f, -25f, 0f, 32f);
            yield return DialoguePlayer.Say("FN_D01", det);
        }

        void OpenConsole()
        {
            if (phase != Phase.Arrive) return;
            phase = Phase.Task;
            det.transform.position = consoleSpot; CineKit.Face(det, monitorWall);
            CineKit.Anim(det).gesture = Gesture.Reach; CineKit.Anim(det).lookPoint = monitorWall;
            cam.Cut(consoleSpot + new Vector3(0.9f, 1.75f, -1.4f), monitorWall + Vector3.up * 0.2f, 46f);
            Atmosphere.CinematicDof(false);
            InputLock.Lock("console", true);
            console = DetonatorConsole.Create(this);
        }

        // ---- hooks for the capture tests
        public string PhaseName => phase.ToString();
        public void TestAutopilot() { if (bike) bike.autopilot = true; }
        public void TestExpire() { if (clockRunning) TimeLeft = 0.05f; }
        public void TestSolve() { if (phase == Phase.Task) ConsoleSolved(); }

        // called by the console
        public void Penalty(float seconds) { TimeLeft = Mathf.Max(0f, TimeLeft - seconds); countdown.Set(TimeLeft); countdown.Flash(); }

        public void ConsoleSolved()
        {
            if (phase != Phase.Task) return;
            Win();
        }

        // ================================================================== outcomes

        void StopTheClock()
        {
            clockRunning = false; bombing = false;
            if (bike) { bike.controllable = false; bike.cameraActive = false; bike.EngineOff(); }
            cam.enabled = true;
            fx.SetObjective("", false); fx.Controls(false);
            InputLock.Unlock("console");
            if (console) { Destroy(console.gameObject); console = null; }
            if (runner.IsPlaying) runner.Skip();
        }

        void Lose()
        {
            if (phase == Phase.Lost || phase == Phase.Won) return;
            Phase was = phase;
            phase = Phase.Lost;
            StopTheClock();
            countdown.Set(0f); countdown.Expired();
            runner.Play(LoseScript(was), ShowYouLost, null);
        }

        void Win()
        {
            phase = Phase.Won;
            StopTheClock();
            countdown.Defused();
            runner.Play(WinScript(), GoToEpilogue, null);
        }

        // ------------------------------------------------------------------ LOSE

        IEnumerator LoseScript(Phase was)
        {
            Atmosphere.CinematicDof(true);
            AudioManager.Instance.StopMusic();
            alarm = AudioManager.Instance.PlayLoop("alarm", 0.35f);
            var dA = CineKit.Anim(det);

            // --- 1. The whole city goes up.
            if (det.transform.parent == bike.seat) det.transform.SetParent(world, true);
            // looking down the main road as the street is torn apart, far end first
            cam.Move(new Vector3(108f, 16f, -4f), new Vector3(-20f, 4f, 2f), new Vector3(100f, 22f, -2f), new Vector3(-10f, 2f, 0f), 11f, 52f, 46f);
            AudioManager.Instance.PlayMusic("music_grief", 0.6f);
            var cityGlow = Prim.PointLight(world, new Vector3(20f, 30f, 0f), new Color(1f, 0.45f, 0.15f), 0f, 160f);
            StartCoroutine(Glow(cityGlow));
            var order = buildings.OrderBy(b => b.position.x + Random.Range(-25f, 25f)).ToList();
            for (int i = 0; i < 26; i++)
            {
                if (i < order.Count) StartCoroutine(Collapse(order[i]));
                Vector3 p = i < order.Count ? BuildingCentre(order[i]) : new Vector3(Random.Range(-100f, 100f), 10f, Random.Range(-30f, 30f));
                Blast(p + Vector3.up * Random.Range(2f, 10f), Random.Range(0.5f, 0.9f), 30f);
                yield return new WaitForSeconds(0.38f);
            }
            for (int i = 0; i < 8; i++)
            {
                Blast(new Vector3(Random.Range(-150f, 150f), Random.Range(15f, 35f), Random.Range(60f, 140f) * (Random.value < 0.5f ? -1 : 1)), 1.3f, 30f);
                yield return new WaitForSeconds(0.25f);
            }
            yield return new WaitForSeconds(1.5f);

            countdown.Hide();
            // --- 2. The control room. He knows.
            det.transform.position = consoleSpot; CineKit.Face(det, monitorWall);
            dA.sitting = false; dA.gesture = Gesture.None; dA.lookPoint = monitorWall; dA.expression = Expression.Grief;
            foreach (var l in roomLights) if (l) l.color = new Color(1f, 0.25f, 0.2f);
            kit.Close(det, 0.8f, 20f, 0f, 30f);
            yield return new WaitForSeconds(0.8f);
            dA.gesture = Gesture.HeadDown;
            yield return DialoguePlayer.Say("FN_D05", det);
            ExplosionFX.Spawn(consoleSpot + new Vector3(0, 1.2f, 1.8f), this, camC.transform, 0.18f, -1f);
            AudioManager.Instance.Play2D("explosion", 1f, 0.8f);
            cam.Shake(3f, 1.5f);
            yield return fx.Flash(Color.white, 0.12f, 1.2f);
            yield return new WaitForSeconds(0.4f);

            // --- 3. The rooftop. Bilal and the Riddler watch it burn.
            if (alarm) { AudioManager.Instance.StopLoop(alarm); alarm = null; }
            var rA = CineKit.Anim(riddler); var oA = CineKit.Anim(officer);
            rA.gesture = Gesture.Restrained; rA.expression = Expression.Smirk;
            Vector3 burn = roof.explosionPoint.position;
            oA.lookTarget = null; oA.lookPoint = burn; oA.expression = Expression.Shocked; oA.gesture = Gesture.None;
            rA.lookPoint = burn;
            CineKit.Face(riddler, burn); CineKit.Face(officer, burn);
            StartCoroutine(Barrage(burn, 9f));
            // over their shoulders: the city burning beyond the roof edge
            Vector3 mid = (riddler.transform.position + officer.transform.position) * 0.5f;
            Vector3 away = (mid - burn); away.y = 0; away.Normalize();
            cam.Cut(mid + away * 4.5f + Vector3.up * 2.6f, burn + Vector3.up * 10f, 50f);
            yield return new WaitForSeconds(1.2f);
            kit.Close(officer, 0.85f, -20f, 0f, 32f);
            yield return DialoguePlayer.Say("FN_O03", officer);

            // --- 4. The Riddler remembers his son.
            kit.PushIn(riddler, 1.0f, 0.55f, 15f, 4f, 30f);
            rA.expression = Expression.Sad;
            yield return new WaitForSeconds(1.6f);
            yield return fx.Flash(new Color(1f, 0.85f, 0.6f), 0.4f, 0.8f);
            fx.Memory(true);
            yield return AliMemory();
            yield return fx.Flash(new Color(1f, 0.85f, 0.6f), 0.2f, 0.6f);
            fx.Memory(false);
            rA.gesture = Gesture.Cheer; rA.expression = Expression.Manic; rA.lookPoint = burn + Vector3.up * 40f;
            cam.handheld = 1f;
            cam.Cut(riddler.EyePoint + riddler.transform.forward * 1.2f + Vector3.down * 0.5f + riddler.transform.right * 0.3f, riddler.EyePoint, 34f);
            kit.Par(DialoguePlayer.Say("FN_R07", riddler, true, true));
            yield return new WaitForSeconds(2.8f);
            // the last blast takes the rooftop
            ExplosionFX.Spawn(roof.riddlerMark.position + new Vector3(2f, 0.5f, 5f), this, camC.transform, 0.55f, -1f);
            AudioManager.Instance.Play2D("explosion", 1f, 0.7f);
            cam.Shake(3.5f, 2f);
            yield return fx.Flash(Color.white, 0.1f, 0.4f);
            cam.handheld = 0f;
            yield return gm.Fader.FadeTo(1f, 0.6f);
            AudioManager.Instance.StopMusic();
            yield return new WaitForSeconds(1.2f);
        }

        IEnumerator Glow(Light l)
        {
            for (float t = 0; t < 4f; t += Time.deltaTime) { l.intensity = Mathf.Lerp(0f, 5f, t / 4f); yield return null; }
        }

        IEnumerator Barrage(Vector3 around, float time)
        {
            for (float t = 0; t < time; t += 0.45f)
            {
                Blast(around + new Vector3(Random.Range(-90f, 90f), Random.Range(-5f, 25f), Random.Range(-40f, 40f)), Random.Range(0.7f, 1.3f), 25f);
                yield return new WaitForSeconds(0.45f);
            }
        }

        static Bounds Bounds(Transform b)
        {
            var rs = b.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(b.position, Vector3.one);
            var bounds = rs[0].bounds; foreach (var r in rs) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        static Vector3 BuildingCentre(Transform b) => Bounds(b).center;

        /// <summary>A blown-out, burning hole left on the facade after a blast.</summary>
        IEnumerator Scorch(Vector3 pos, float side)
        {
            yield return new WaitForSeconds(0.3f);
            var hole = Prim.Box("BlastHole", world, new Vector3(pos.x, pos.y, side * (Mathf.Abs(pos.z) + 0.75f)), new Vector3(Random.Range(3f, 5f), Random.Range(2f, 3.5f), 0.1f),
                MatLib.Emissive(new Color(0.05f, 0.02f, 0.01f), new Color(1f, 0.35f, 0.06f), 1.2f), false);
            Prim.Box("Soot", world, new Vector3(pos.x, pos.y + 1.6f, side * (Mathf.Abs(pos.z) + 0.72f)), new Vector3(6f, 4.5f, 0.05f), MatLib.Lit(new Color(0.03f, 0.03f, 0.03f), 0f), false);
        }

        /// <summary>Buildings are static-batched, so the real one is hidden and a stand-in falls in its place.</summary>
        IEnumerator Collapse(Transform b)
        {
            var rs = b.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) yield break;
            var bounds = rs[0].bounds; foreach (var r in rs) bounds.Encapsulate(r.bounds);
            foreach (var r in rs) r.enabled = false;
            var proxy = Prim.Box("Collapsing", world, bounds.center, bounds.size, MatLib.Lit(new Color(0.16f, 0.14f, 0.13f), 0.1f), false).transform;
            Prim.Box("Burning", proxy, new Vector3(0, 0, -0.505f), new Vector3(0.9f, 0.9f, 0.01f), MatLib.Emissive(new Color(0.2f, 0.06f, 0.02f), new Color(1f, 0.35f, 0.08f), 1.6f), false);
            float tilt = Random.Range(-14f, 14f);
            Vector3 start = bounds.center;
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                float u = t / 3.2f;
                proxy.position = start + Vector3.down * bounds.size.y * 0.85f * u * u;
                proxy.rotation = Quaternion.Euler(tilt * u, 0, tilt * 0.6f * u);
                yield return null;
            }
        }

        /// <summary>A warm memory: Ali, five years old, laughing with a puzzle box in the park.</summary>
        IEnumerator AliMemory()
        {
            var ali = CineKit.Actor(new HumanoidLook
            {
                name = "Ali (memory)", height = 1.08f, build = 0.85f, skin = new Color(0.66f, 0.48f, 0.36f),
                top = new Color(0.95f, 0.75f, 0.2f), bottom = new Color(0.2f, 0.3f, 0.55f), hairStyle = HairStyle.Short, age = 5f
            }, parkRoot, parkRoot.position + new Vector3(0, 0, 1.2f), 180f);
            var aA = CineKit.Anim(ali); aA.expression = Expression.Smirk; aA.gesture = Gesture.HoldUp;
            Vector3 aEye = ali.EyePoint;
            cam.Move(aEye + new Vector3(-0.6f, 0.15f, -2.4f), aEye, aEye + new Vector3(-0.2f, 0.05f, -1.3f), aEye, 4f, 34f, 30f);
            yield return new WaitForSeconds(1.6f);
            aA.gesture = Gesture.Laugh;
            yield return CineKit.Walk(ali, 1.6f, parkRoot.position + new Vector3(0.9f, 0, 1.0f));
            aA.gesture = Gesture.Cheer;
            yield return new WaitForSeconds(1.6f);
            Destroy(ali.gameObject);
        }

        void ShowYouLost()
        {
            kit.StopAll();
            gm.Fader.Set(1f);
            AudioManager.Instance.StopMusic();
            if (alarm) { AudioManager.Instance.StopLoop(alarm); alarm = null; }
            countdown.Hide();
            // permadeath: this run is over
            if (gm.Run != null) { gm.Run.deaths++; SaveManager.DeleteRun(); }
            InputLock.Lock("lost", true);
            YouLostPanel.Show(() =>
            {
                InputLock.Unlock("lost");
                gm.StartNewRun();
                gm.LoadScene(SceneIds.MainMenu);
            });
        }

        // ------------------------------------------------------------------ WIN

        IEnumerator WinScript()
        {
            Atmosphere.CinematicDof(true);
            var dA = CineKit.Anim(det);
            AudioManager.Instance.StopMusic();
            if (rainLoop) { AudioManager.Instance.StopLoop(rainLoop); rainLoop = null; }   // the storm is over
            // --- 1. Silence. Then he breathes.
            foreach (var l in roomLights) if (l) l.color = new Color(0.75f, 1f, 0.8f);
            det.transform.position = consoleSpot; CineKit.Face(det, monitorWall);
            dA.gesture = Gesture.None; dA.lookPoint = monitorWall; dA.expression = Expression.Shocked;
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return new WaitForSeconds(2.2f);
            dA.expression = Expression.Smirk; dA.gesture = Gesture.Cheer; dA.lookPoint = monitorWall + Vector3.up * 2f;
            AudioManager.Instance.PlayMusic("music_ending", 0.5f);
            cam.Cut(det.EyePoint + det.transform.forward * 1.6f + Vector3.down * 0.4f + det.transform.right * 0.5f, det.EyePoint, 38f);
            yield return new WaitForSeconds(2.0f);
            dA.gesture = Gesture.HandOnChest; dA.expression = Expression.Sad; dA.lookPoint = null;
            kit.PushIn(det, 0.9f, 0.6f, -15f, 4f, 30f);
            yield return new WaitForSeconds(1.4f);

            countdown.Hide();
            // --- 2. He remembers his daughter.
            yield return fx.Flash(new Color(1f, 0.85f, 0.6f), 0.4f, 0.8f);
            fx.Memory(true);
            yield return HaniaMemory();
            yield return fx.Flash(new Color(1f, 0.85f, 0.6f), 0.2f, 0.6f);
            fx.Memory(false);

            // --- 3. On the rooftop, the Riddler sees the city still standing.
            var rA = CineKit.Anim(riddler); var oA = CineKit.Anim(officer);
            Vector3 cityDir = roof.explosionPoint.position;
            CineKit.Face(riddler, cityDir);
            rA.lookPoint = cityDir; rA.expression = Expression.Shocked; rA.gesture = Gesture.Restrained;
            oA.lookTarget = riddler.head; oA.expression = Expression.Angry;
            kit.Close(riddler, 1.6f, 30f, -0.2f, 40f);
            yield return new WaitForSeconds(2.0f);
            rA.expression = Expression.Grief; rA.shake = 1f; rA.lookPoint = null; rA.lookTarget = officer.head;
            kit.Close(riddler, 0.8f, 15f, 0f, 30f);
            yield return DialoguePlayer.Say("FN_R04", riddler, true, true);
            rA.gesture = Gesture.HeadDown;
            yield return new WaitForSeconds(0.6f);
            yield return gm.Fader.FadeTo(1f, 0.8f);

            // --- 4. The cell.
            riddler.transform.position = corridorSpot + new Vector3(-0.6f, 0, 0); CineKit.Face(riddler, cellInside);
            officer.transform.position = corridorSpot + new Vector3(-1.4f, 0, -0.2f); CineKit.Face(officer, cellInside);
            rA.shake = 0.4f; rA.gesture = Gesture.Restrained; rA.lookTarget = null; rA.lookPoint = null;
            oA.gesture = Gesture.Reach; oA.lookTarget = riddler.head;
            cellDoor.localRotation = Quaternion.Euler(0, -100, 0);
            cam.Cut(cellInside + new Vector3(1.2f, 1.6f, 1.0f), corridorSpot + Vector3.up * 1.3f, 42f);
            StartCoroutine(gm.Fader.FadeTo(0f, 0.6f));
            kit.Par(CineKit.Walk(officer, 1.2f, corridorSpot + new Vector3(-0.4f, 0, -0.2f)));
            yield return DialoguePlayer.Say("FN_O01", officer);
            yield return CineKit.Walk(riddler, 1.4f, cellInside);
            rA.gesture = Gesture.HeadDown;
            oA.gesture = Gesture.None;
            yield return SwingDoor(-100f, 0f, 0.35f);
            AudioManager.Play3D("cell_door", cellDoorPos, 1f, 2f, 25f);
            cam.Shake(0.8f, 0.6f);
            yield return new WaitForSeconds(1.6f);
            yield return gm.Fader.FadeTo(1f, 0.8f);

            // --- 5. Karachi stands for him.
            AudioManager.Instance.SetMusicLevel(0.25f);
            var traffic = city.root.Find("Traffic");
            if (traffic) traffic.gameObject.SetActive(false);   // the road is closed for him
            var crowd = Ovation(out Vector3 stage);
            det.transform.SetParent(world, true);
            det.transform.position = stage; det.transform.rotation = Quaternion.Euler(0, 180, 0);
            dA.gesture = Gesture.None; dA.expression = Expression.Neutral; dA.lookTarget = null; dA.lookPoint = stage + new Vector3(0, 1.6f, -10f); dA.sitting = false;
            officer.transform.position = stage + new Vector3(-1.4f, 0, 0.1f); officer.transform.rotation = Quaternion.Euler(0, 180, 0);
            oA.gesture = Gesture.None; oA.lookTarget = null; oA.lookPoint = stage + new Vector3(0, 1.6f, -10f); oA.expression = Expression.Neutral;
            var applause = AudioManager.Instance.PlayLoop("applause", 0.55f);
            cam.Move(stage + new Vector3(0, 1.3f, -16f), stage + Vector3.up * 1.4f, stage + new Vector3(2.5f, 2.6f, -9f), stage + Vector3.up * 1.6f, 9f, 44f, 34f);
            StartCoroutine(gm.Fader.FadeTo(0f, 0.8f));
            yield return new WaitForSeconds(3.5f);
            oA.gesture = Gesture.Explain;
            kit.Close(officer, 1.0f, -25f, 0f, 34f);
            yield return DialoguePlayer.Say("FN_O02", officer);
            oA.gesture = Gesture.Salute; oA.lookPoint = null; oA.lookTarget = det.head;
            dA.gesture = Gesture.HandOnChest;
            cam.Move(det.EyePoint + new Vector3(-0.4f, -0.1f, -1.5f), det.EyePoint, det.EyePoint + new Vector3(-0.2f, -0.05f, -0.95f), det.EyePoint, 5f, 32f, 28f);
            yield return new WaitForSeconds(3.5f);
            cam.Cut(stage + new Vector3(0.7f, 2.1f, 1.8f), stage + new Vector3(-0.5f, 1.0f, -9f), 52f);   // over his shoulder, out over the crowd
            yield return new WaitForSeconds(3.0f);
            yield return gm.Fader.FadeTo(1f, 1.2f);
            if (applause) AudioManager.Instance.StopLoop(applause);
            foreach (var p in crowd) if (p) Destroy(p.gameObject);

            // --- 6. One last visit to the cell.
            AudioManager.Instance.SetMusicLevel(0f);
            riddler.transform.position = cellInside + new Vector3(0, 0, 0.55f); CineKit.Face(riddler, corridorSpot);
            rA.sitting = true; rA.shake = 0f; rA.gesture = Gesture.HeadDown; rA.expression = Expression.Sad; rA.lookTarget = null; rA.lookPoint = null;
            det.transform.position = corridorSpot; CineKit.Face(det, cellInside);
            dA.gesture = Gesture.None; dA.expression = Expression.Neutral; dA.lookTarget = riddler.head; dA.lookPoint = null;
            officer.transform.position = corridorSpot + new Vector3(-4f, 0, -0.3f);
            cam.Cut(corridorSpot + new Vector3(-1.6f, 1.55f, -0.9f), cellInside + Vector3.up * 0.9f, 40f);
            StartCoroutine(gm.Fader.FadeTo(0f, 1.0f));
            yield return new WaitForSeconds(1.4f);
            kit.OTS(riddler, det, 1f, 34f);
            yield return DialoguePlayer.Say("FN_D03", det);
            rA.gesture = Gesture.None; rA.lookTarget = det.head;
            kit.Close(riddler, 0.9f, -15f, 0f, 30f);
            yield return DialoguePlayer.Say("FN_R05", riddler);
            dA.expression = Expression.Shocked;
            kit.Close(det, 0.85f, 15f, 0f, 30f);
            yield return DialoguePlayer.Say("FN_D04", det);
            rA.expression = Expression.Smirk;
            kit.PushIn(riddler, 0.9f, 0.45f, -10f, 6f, 28f);
            yield return DialoguePlayer.Say("FN_R06", riddler);
            yield return new WaitForSeconds(0.8f);
            yield return gm.Fader.FadeTo(1f, 1.5f);
        }

        /// <summary>
        /// A warm memory at home: the detective on the sofa, Hania showing him a drawing, then running into his arms.
        /// The real detective rig is used (moved into the memory set), so it is unmistakably him.
        /// </summary>
        IEnumerator HaniaMemory()
        {
            var dA = CineKit.Anim(det);
            Vector3 seat = haniaRoot.TransformPoint(new Vector3(-0.3f, 0, 1.55f));
            det.transform.SetParent(world, true);
            det.transform.SetPositionAndRotation(seat, Quaternion.Euler(0, 180, 0));
            dA.sitting = true; dA.gesture = Gesture.None; dA.expression = Expression.Smirk; dA.lookPoint = null; dA.shake = 0f;
            var hania = CineKit.Actor(new HumanoidLook
            {
                name = "Hania (memory)", height = 1.25f, build = 0.85f, female = true, skin = new Color(0.66f, 0.49f, 0.37f),
                top = new Color(0.9f, 0.45f, 0.55f), bottom = new Color(0.95f, 0.88f, 0.9f), outfit = Outfit.ShalwarKameez,
                hairStyle = HairStyle.Ponytail, hair = new Color(0.08f, 0.06f, 0.05f), age = 8f
            }, haniaRoot, haniaRoot.TransformPoint(new Vector3(0.75f, 0, 0.55f)), 0f);
            var hA = CineKit.Anim(hania);
            CineKit.Face(hania, det.transform.position);
            hA.expression = Expression.Smirk; hA.gesture = Gesture.HoldUp; hA.lookTarget = det.head;
            dA.lookTarget = hania.head;
            // the drawing she is holding up for him
            var drawing = Prim.Box("Drawing", hania.transform, new Vector3(0, 0.95f, 0.22f), new Vector3(0.32f, 0.24f, 0.01f), MatLib.Lit(new Color(0.97f, 0.95f, 0.88f), 0.1f), false);
            Prim.Box("Sun", drawing.transform, new Vector3(0.25f, 0.2f, 0.6f), new Vector3(0.25f, 0.3f, 0.5f), MatLib.Lit(new Color(1f, 0.75f, 0.1f), 0.1f), false);
            Prim.Box("House", drawing.transform, new Vector3(-0.15f, -0.15f, 0.6f), new Vector3(0.35f, 0.4f, 0.5f), MatLib.Lit(new Color(0.85f, 0.2f, 0.2f), 0.1f), false);

            // 1. a two-shot from the front of the room: both of them, both faces lit
            Vector3 mid = (det.EyePoint + hania.EyePoint) * 0.5f;
            Vector3 camPos = mid + new Vector3(0.1f, 0.15f, -2.6f);
            cam.Cut(camPos, mid + Vector3.down * 0.1f, 40f);
            kit.LightAt(mid, camPos);
            yield return new WaitForSeconds(2.6f);
            // 2. him, smiling at her
            kit.Close(det, 0.95f, 25f, 0f, 30f);
            yield return DialoguePlayer.Say("FN_D02", det);
            // 3. her, laughing
            hA.gesture = Gesture.Laugh; hA.expression = Expression.Smirk;
            {
                // from beside him, so we see her face as she laughs at him
                Vector3 hEye = hania.EyePoint;
                Vector3 toDet = det.EyePoint - hEye; toDet.y = 0; toDet.Normalize();
                Vector3 side = Vector3.Cross(Vector3.up, toDet);   // she faces him, so the camera sits on his side of her
                Vector3 camDir = (toDet + side * 0.55f).normalized;
                Vector3 hCam = hEye + camDir * 0.75f + Vector3.up * 0.06f;
                cam.Cut(hCam, hEye, 32f);
                kit.LightAt(hEye, hCam);
            }
            yield return new WaitForSeconds(1.8f);
            // 4. she runs round to his side, leans in and tells him
            Destroy(drawing);
            hA.gesture = Gesture.None;
            Vector3 beside = det.transform.position + new Vector3(0.55f, 0, -0.4f);
            cam.Cut(camPos, mid + Vector3.down * 0.1f, 40f);
            kit.LightAt(mid, camPos);
            yield return CineKit.Walk(hania, 1.4f, beside);
            hania.transform.rotation = Quaternion.Euler(0, 180, 0);   // facing the room, head turned up to him
            hA.lookTarget = det.head; hA.expression = Expression.Smirk; hA.gesture = Gesture.HandOnChest;
            dA.lookTarget = hania.head; dA.gesture = Gesture.Reach;
            {
                Vector3 two = (det.EyePoint + hania.EyePoint) * 0.5f;
                Vector3 hCam = two + new Vector3(0.12f, 0.02f, -1.25f);
                cam.Move(hCam + new Vector3(0, 0, -0.35f), two, hCam, two, 4f, 36f, 34f);
                kit.LightAt(two, hCam);
            }
            yield return new WaitForSeconds(0.4f);
            yield return DialoguePlayer.Say("FN_H01", hania);
            dA.expression = Expression.Sad; dA.gesture = Gesture.HandOnChest;
            yield return new WaitForSeconds(0.9f);
            dA.expression = Expression.Smirk;
            yield return new WaitForSeconds(1.4f);
            Destroy(hania.gameObject);
            dA.sitting = false; dA.lookTarget = null;
        }

        IEnumerator SwingDoor(float from, float to, float time)
        {
            for (float t = 0; t < time; t += Time.deltaTime)
            {
                cellDoor.localRotation = Quaternion.Euler(0, Mathf.Lerp(from, to, t / time), 0);
                yield return null;
            }
            cellDoor.localRotation = Quaternion.Euler(0, to, 0);
        }

        /// <summary>The people of Karachi in front of Empress Market, clapping and cheering.</summary>
        List<HumanoidRig> Ovation(out Vector3 stage)
        {
            stage = new Vector3(80f, 0f, 9.4f);
            var people = new List<HumanoidRig>();
            var r = new System.Random(2026);
            for (int row = 0; row < 5; row++)
                for (int i = 0; i < 9; i++)
                {
                    var pos = new Vector3(70f + i * 2.4f + (float)r.NextDouble() * 1.2f, 0f, 5.2f - row * 2.2f + (float)r.NextDouble() * 0.8f);
                    var p = CineKit.Actor(CharacterCatalog.Pedestrian(r), world, pos, 0f);
                    CineKit.Face(p, stage);
                    var a = CineKit.Anim(p);
                    a.gesture = r.NextDouble() < 0.7 ? Gesture.Clap : Gesture.Cheer;
                    a.expression = Expression.Smirk; a.lookPoint = stage + Vector3.up * 1.6f;
                    people.Add(p);
                }
            Prim.SpotLight(world, stage + new Vector3(0, 6f, -5f), new Vector3(50, 0, 0), new Color(1f, 0.85f, 0.65f), 8f, 14f, 40f);
            Prim.PointLight(world, new Vector3(80f, 6f, 0f), new Color(1f, 0.8f, 0.6f), 5f, 28f);
            Prim.PointLight(world, new Vector3(80f, 3f, 8f), new Color(1f, 0.85f, 0.7f), 3f, 8f);
            return people;
        }

        void GoToEpilogue()
        {
            if (gm.Run != null) { gm.Run.objectiveStep = Mathf.Max(gm.Run.objectiveStep, 7); gm.SaveRun(); }   // case closed
            kit.StopAll();
            AudioManager.Instance.StopMusic();
            countdown.Hide();
            gm.LoadScene(SceneIds.JokerEnding);
        }

        // ================================================================== sets

        void BuildControlCentre()
        {
            var root = Prim.Group("Traffic Control Centre", world, new Vector3(-123f, 0, 0));
            var conc = MatLib.Lit(new Color(0.32f, 0.33f, 0.35f), 0.25f);
            Prim.Box("Block", root, new Vector3(0, 7f, 0), new Vector3(16f, 14f, 22f), conc);
            Prim.Box("Plinth", root, new Vector3(8.2f, 0.2f, 0), new Vector3(0.6f, 0.4f, 22f), MatLib.Lit(new Color(0.2f, 0.2f, 0.21f), 0.2f));
            for (int f = 0; f < 3; f++)
                Prim.Box("WindowBand", root, new Vector3(8.02f, 4.5f + f * 3.4f, 0), new Vector3(0.05f, 1.4f, 19f), MatLib.Emissive(new Color(0.05f, 0.08f, 0.1f), new Color(0.35f, 0.6f, 0.9f), 0.5f), false);
            Prim.Box("Doors", root, new Vector3(8.03f, 1.3f, 0), new Vector3(0.05f, 2.6f, 2.6f), MatLib.Emissive(new Color(0.1f, 0.12f, 0.12f), new Color(0.7f, 0.85f, 0.9f), 0.8f), false);
            Prim.Box("SignBoard", root, new Vector3(8.06f, 3.2f, 0), new Vector3(0.1f, 0.8f, 9f), MatLib.Lit(new Color(0.08f, 0.1f, 0.12f), 0.4f), false);
            UIFactory.WorldText(root, "TRAFFIC CONTROL CENTRE", new Vector3(8.13f, 3.2f, 0), new Vector3(0, -90, 0), new Vector2(8.6f, 0.6f), 80, new Color(1f, 0.85f, 0.4f));
            Prim.Cyl("Mast", root, new Vector3(-2f, 17f, 4f), 0.25f, 6f, MatLib.Lit(new Color(0.5f, 0.5f, 0.5f), 0.5f, 0.8f), false);
            Prim.PointLight(root, new Vector3(-2f, 20.2f, 4f), new Color(1f, 0.1f, 0.1f), 2f, 8f);
            Prim.SpotLight(root, new Vector3(13f, 6f, 0), new Vector3(30, -90, 0), new Color(1f, 0.9f, 0.75f), 6f, 22f, 60f);
            tccDoor = root.TransformPoint(new Vector3(8.6f, 0, 0));
        }

        void BuildControlRoom(Vector3 at)
        {
            roomRoot = Prim.Group("Control Room", world, at);
            var wall = MatLib.Lit(new Color(0.12f, 0.13f, 0.15f), 0.3f);
            Prim.Box("Floor", roomRoot, new Vector3(0, -0.05f, 0), new Vector3(12, 0.1f, 10), MatLib.Lit(new Color(0.07f, 0.07f, 0.08f), 0.4f));
            Prim.Box("Ceiling", roomRoot, new Vector3(0, 3.6f, 0), new Vector3(12, 0.1f, 10), wall);
            Prim.Box("WallN", roomRoot, new Vector3(0, 1.8f, 5f), new Vector3(12, 3.6f, 0.2f), wall);
            Prim.Box("WallS", roomRoot, new Vector3(0, 1.8f, -5f), new Vector3(12, 3.6f, 0.2f), wall);
            Prim.Box("WallE", roomRoot, new Vector3(6f, 1.8f, 0), new Vector3(0.2f, 3.6f, 10), wall);
            Prim.Box("WallW", roomRoot, new Vector3(-6f, 1.8f, 0), new Vector3(0.2f, 3.6f, 10), wall);
            // the video wall: the city's junctions, one camera per screen
            var cityMap = TextureFactory.Noise("junctionfeed", new Color(0.05f, 0.12f, 0.1f), new Color(0.15f, 0.45f, 0.35f), 64, 10f, 77);
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 3; y++)
                {
                    Prim.Box("Bezel", roomRoot, new Vector3(-3.2f + x * 1.6f, 1.0f + y * 0.92f, 4.85f), new Vector3(1.55f, 0.88f, 0.06f), MatLib.Lit(Color.black, 0.6f), false);
                    var m = MatLib.Emissive(new Color(0.05f, 0.1f, 0.08f), (x + y) % 4 == 0 ? new Color(0.9f, 0.25f, 0.2f) : new Color(0.3f, 0.75f, 0.55f), 0.9f);
                    Prim.Box("Screen", roomRoot, new Vector3(-3.2f + x * 1.6f, 1.0f + y * 0.92f, 4.81f), new Vector3(1.45f, 0.8f, 0.01f), m, false);
                }
            Prim.Box("Console", roomRoot, new Vector3(0, 0.45f, 2.6f), new Vector3(3.6f, 0.9f, 0.9f), MatLib.Lit(new Color(0.1f, 0.1f, 0.11f), 0.5f));
            Prim.Box("ConsoleTop", roomRoot, new Vector3(0, 0.93f, 2.55f), new Vector3(3.7f, 0.06f, 1.0f), MatLib.Lit(new Color(0.18f, 0.18f, 0.2f), 0.6f));
            Prim.Box("Keyboard", roomRoot, new Vector3(0, 0.97f, 2.35f), new Vector3(0.5f, 0.02f, 0.18f), MatLib.Lit(new Color(0.05f, 0.05f, 0.05f), 0.4f), false);
            Prim.Box("Terminal", roomRoot, new Vector3(0, 1.2f, 2.85f), new Vector3(0.7f, 0.42f, 0.04f), MatLib.Emissive(new Color(0.02f, 0.05f, 0.03f), new Color(0.3f, 0.9f, 0.45f), 1.1f), false);
            consoleSpot = roomRoot.TransformPoint(new Vector3(0, 0, 1.75f));
            monitorWall = roomRoot.TransformPoint(new Vector3(0, 1.9f, 4.8f));
            roomLights.Add(Prim.PointLight(roomRoot, new Vector3(0, 3.2f, 1f), new Color(0.75f, 0.85f, 1f), 2.2f, 9f));
            roomLights.Add(Prim.PointLight(roomRoot, new Vector3(0, 2f, 4f), new Color(0.4f, 0.9f, 0.7f), 1.6f, 6f));
            roomLights.Add(Prim.PointLight(roomRoot, new Vector3(-4f, 3f, -2f), new Color(1f, 0.3f, 0.25f), 1.2f, 7f));
            RainFX.Indoors.Add(new Bounds(at + Vector3.up * 2f, new Vector3(14f, 8f, 12f)));
        }

        void BuildJail(Vector3 at)
        {
            jailRoot = Prim.Group("Jail", world, at);
            var wall = MatLib.Lit(new Color(0.36f, 0.37f, 0.35f), 0.2f);
            var steel = MatLib.Lit(new Color(0.25f, 0.26f, 0.28f), 0.6f, 0.9f);
            Prim.Box("Floor", jailRoot, new Vector3(0, -0.05f, 0), new Vector3(10, 0.1f, 8), MatLib.Lit(new Color(0.2f, 0.2f, 0.19f), 0.3f));
            Prim.Box("Ceiling", jailRoot, new Vector3(0, 3.0f, 0), new Vector3(10, 0.1f, 8), wall);
            Prim.Box("BackWall", jailRoot, new Vector3(0, 1.5f, 3.2f), new Vector3(10, 3f, 0.2f), wall);
            Prim.Box("CorridorWall", jailRoot, new Vector3(0, 1.5f, -2.6f), new Vector3(10, 3f, 0.2f), wall);
            Prim.Box("CellWallL", jailRoot, new Vector3(-1.6f, 1.5f, 1.8f), new Vector3(0.2f, 3f, 2.8f), wall);
            Prim.Box("CellWallR", jailRoot, new Vector3(1.6f, 1.5f, 1.8f), new Vector3(0.2f, 3f, 2.8f), wall);
            // the bars: a fixed run and a hinged door
            for (int i = 0; i < 6; i++) Prim.Cyl("Bar", jailRoot, new Vector3(-1.45f + i * 0.17f, 1.5f, 0.4f), 0.035f, 3f, steel, false);
            Prim.Box("BarRail", jailRoot, new Vector3(0, 2.9f, 0.4f), new Vector3(3.2f, 0.08f, 0.08f), steel, false);
            cellDoor = Prim.Group("CellDoor", jailRoot, new Vector3(-0.45f, 0, 0.4f));
            for (int i = 0; i < 9; i++) Prim.Cyl("DoorBar", cellDoor, new Vector3(0.09f + i * 0.2f, 1.25f, 0), 0.035f, 2.5f, steel, false);
            foreach (float y in new[] { 0.15f, 1.25f, 2.45f }) Prim.Box("DoorRail", cellDoor, new Vector3(0.9f, y, 0), new Vector3(1.85f, 0.06f, 0.06f), steel, false);
            Prim.Box("Bench", jailRoot, new Vector3(0, 0.42f, 2.75f), new Vector3(2.6f, 0.08f, 0.6f), MatLib.Lit(new Color(0.3f, 0.22f, 0.15f), 0.2f));
            Prim.Box("Window", jailRoot, new Vector3(0, 2.3f, 3.09f), new Vector3(0.7f, 0.4f, 0.02f), MatLib.Emissive(new Color(0.1f, 0.12f, 0.18f), new Color(0.4f, 0.5f, 0.75f), 0.6f), false);
            Prim.PointLight(jailRoot, new Vector3(0, 2.7f, 1.2f), new Color(0.85f, 0.95f, 0.85f), 1.0f, 5f);
            Prim.PointLight(jailRoot, new Vector3(-2.5f, 2.7f, -1.2f), new Color(1f, 0.9f, 0.75f), 3.2f, 8f);
            Prim.PointLight(jailRoot, new Vector3(2.5f, 2.7f, -1.4f), new Color(1f, 0.9f, 0.75f), 2.4f, 7f);
            cellInside = jailRoot.TransformPoint(new Vector3(0.1f, 0, 1.9f));
            cellDoorPos = jailRoot.TransformPoint(new Vector3(0.45f, 1.2f, 0.4f));
            corridorSpot = jailRoot.TransformPoint(new Vector3(0.3f, 0, -0.9f));
            RainFX.Indoors.Add(new Bounds(at + Vector3.up * 1.5f, new Vector3(12f, 6f, 10f)));
        }

        void BuildMemories(Vector3 at)
        {
            // Ali's park: warm late-afternoon light, a bench, a tree and toy blocks
            parkRoot = Prim.Group("Memory - Park", world, at);
            Prim.Box("Grass", parkRoot, new Vector3(0, -0.05f, 2f), new Vector3(16, 0.1f, 16), MatLib.Lit(new Color(0.3f, 0.45f, 0.18f), 0.1f));
            Prim.Box("Sky", parkRoot, new Vector3(0, 4f, 8f), new Vector3(24, 10, 0.2f), MatLib.Emissive(new Color(0.9f, 0.7f, 0.45f), new Color(1f, 0.78f, 0.5f), 0.25f), false);
            Prim.Box("Bench", parkRoot, new Vector3(-1.6f, 0.42f, 2.6f), new Vector3(1.8f, 0.08f, 0.45f), MatLib.Lit(new Color(0.45f, 0.3f, 0.18f), 0.2f));
            Prim.Cyl("Trunk", parkRoot, new Vector3(2.2f, 1.4f, 3.5f), 0.3f, 2.8f, MatLib.Lit(new Color(0.3f, 0.2f, 0.12f), 0.1f));
            Prim.Sphere("Canopy", parkRoot, new Vector3(2.2f, 3.3f, 3.5f), new Vector3(2.8f, 2.2f, 2.8f), MatLib.Lit(new Color(0.25f, 0.42f, 0.16f), 0.1f));
            var rr = new System.Random(5);
            for (int i = 0; i < 6; i++)
                Prim.Box("ToyBlock", parkRoot, new Vector3(-0.6f + (float)rr.NextDouble() * 1.2f, 0.06f, 0.4f + (float)rr.NextDouble() * 0.8f), Vector3.one * 0.12f,
                    MatLib.Lit(Color.HSVToRGB((float)rr.NextDouble(), 0.7f, 0.9f), 0.3f), false);
            Prim.PointLight(parkRoot, new Vector3(-2f, 4f, -2f), new Color(1f, 0.82f, 0.6f), 1.5f, 14f);
            Prim.PointLight(parkRoot, new Vector3(2f, 2f, -1f), new Color(1f, 0.7f, 0.5f), 1.2f, 8f);

            // Hania: a sunlit window at home
            haniaRoot = Prim.Group("Memory - Hania", world, at + new Vector3(0, 0, 80f));
            Prim.Box("Floor", haniaRoot, new Vector3(0, -0.05f, 1f), new Vector3(8, 0.1f, 8), MatLib.Lit(new Color(0.55f, 0.42f, 0.3f), 0.2f));
            Prim.Box("Wall", haniaRoot, new Vector3(0, 2f, 2.2f), new Vector3(8, 4, 0.2f), MatLib.Lit(new Color(0.85f, 0.75f, 0.62f), 0.1f));
            Prim.Box("Window", haniaRoot, new Vector3(0.9f, 1.7f, 2.08f), new Vector3(1.4f, 1.3f, 0.02f), MatLib.Emissive(new Color(1f, 0.9f, 0.7f), new Color(1f, 0.92f, 0.7f), 0.5f), false);
            var fabric = MatLib.Lit(new Color(0.35f, 0.22f, 0.16f), 0.15f);
            Prim.Box("SofaSeat", haniaRoot, new Vector3(-0.3f, 0.25f, 1.65f), new Vector3(1.9f, 0.5f, 0.75f), fabric);
            Prim.Box("SofaBack", haniaRoot, new Vector3(-0.3f, 0.75f, 2.0f), new Vector3(1.9f, 0.6f, 0.2f), fabric);
            Prim.Box("SofaArmL", haniaRoot, new Vector3(-1.3f, 0.45f, 1.65f), new Vector3(0.18f, 0.5f, 0.75f), fabric);
            Prim.Box("SofaArmR", haniaRoot, new Vector3(0.7f, 0.45f, 1.65f), new Vector3(0.18f, 0.5f, 0.75f), fabric);
            Prim.Box("Rug", haniaRoot, new Vector3(0, 0.005f, 0.6f), new Vector3(2.6f, 0.01f, 1.8f), MatLib.Lit(new Color(0.55f, 0.18f, 0.15f), 0.1f), false);
            Prim.Box("Frame", haniaRoot, new Vector3(-1.4f, 1.6f, 2.09f), new Vector3(0.4f, 0.5f, 0.03f), MatLib.Lit(new Color(0.3f, 0.2f, 0.1f), 0.4f), false);
            Prim.PointLight(haniaRoot, new Vector3(0.9f, 1.8f, 0.4f), new Color(1f, 0.85f, 0.62f), 0.9f, 6f);
            Prim.PointLight(haniaRoot, new Vector3(-1.5f, 2.2f, -1.5f), new Color(1f, 0.8f, 0.6f), 0.7f, 7f);
            RainFX.Indoors.Add(new Bounds(at + new Vector3(0, 3f, 40f), new Vector3(30f, 12f, 110f)));
        }
    }

    // ====================================================================== the motorbike

    /// <summary>The detective's motorbike: throttle, brake, steer, with a chase camera.</summary>
    public class Bike : MonoBehaviour
    {
        public Transform seat, model;
        public Camera cam;
        public bool controllable, cameraActive, autopilot;
        public float speed;
        /// <summary>The road this bike is on: the centre line's world z (each district block sits at its own z).</summary>
        public float roadZ;
        public float minX = -114f, maxX = 108f;
        public bool autopilotEast;   // tests: ride east instead of west
        const float MaxSpeed = 24f, Accel = 9f, BrakeDecel = 16f, Drag = 2.2f;
        float yaw, lean, shake;
        Transform frontWheel, backWheel, bars;
        AudioSource engine;
        Vector3 camVel;

        public static Bike Build(Transform parent, Vector3 pos, float yawDeg)
        {
            var root = new GameObject("Motorbike").transform;
            root.SetParent(parent, false);
            root.position = pos; root.rotation = Quaternion.Euler(0, yawDeg, 0);
            var b = root.gameObject.AddComponent<Bike>();
            b.yaw = yawDeg;
            b.model = Prim.Group("Model", root, Vector3.zero);
            var body = MatLib.Lit(new Color(0.08f, 0.08f, 0.09f), 0.7f, 0.4f);
            var chrome = MatLib.Lit(new Color(0.7f, 0.7f, 0.72f), 0.9f, 1f);
            var tyre = MatLib.Lit(new Color(0.03f, 0.03f, 0.03f), 0.3f);
            b.frontWheel = Prim.Group("FrontWheel", b.model, new Vector3(0, 0.33f, 0.72f));
            b.backWheel = Prim.Group("BackWheel", b.model, new Vector3(0, 0.33f, -0.68f));
            foreach (var w in new[] { b.frontWheel, b.backWheel })
            {
                Prim.Cyl("Tyre", w, Vector3.zero, 0.64f, 0.13f, tyre, false, new Vector3(0, 0, 90));
                Prim.Cyl("Rim", w, Vector3.zero, 0.42f, 0.14f, chrome, false, new Vector3(0, 0, 90));
            }
            Prim.Box("Frame", b.model, new Vector3(0, 0.6f, 0), new Vector3(0.16f, 0.16f, 1.1f), body, false, new Vector3(-6, 0, 0));
            Prim.Box("Engine", b.model, new Vector3(0, 0.45f, 0.05f), new Vector3(0.3f, 0.3f, 0.45f), MatLib.Lit(new Color(0.25f, 0.25f, 0.27f), 0.6f, 0.8f), false);
            Prim.Capsule("Tank", b.model, new Vector3(0, 0.82f, 0.28f), new Vector3(0.3f, 0.26f, 0.22f), MatLib.Lit(new Color(0.45f, 0.06f, 0.06f), 0.85f, 0.3f), false, new Vector3(90, 0, 0));
            Prim.Box("Seat", b.model, new Vector3(0, 0.84f, -0.22f), new Vector3(0.28f, 0.08f, 0.55f), MatLib.Lit(new Color(0.05f, 0.04f, 0.04f), 0.3f), false);
            Prim.Box("Fork", b.model, new Vector3(0, 0.62f, 0.64f), new Vector3(0.06f, 0.65f, 0.06f), chrome, false, new Vector3(-24, 0, 0));
            b.bars = Prim.Group("Bars", b.model, new Vector3(0, 1.0f, 0.5f));
            Prim.Box("Handlebar", b.bars, Vector3.zero, new Vector3(0.7f, 0.035f, 0.035f), chrome, false);
            Prim.Cyl("Headlamp", b.model, new Vector3(0, 0.88f, 0.74f), 0.16f, 0.1f, MatLib.Emissive(Color.white, new Color(1f, 0.95f, 0.85f), 2f), false, new Vector3(90, 0, 0));
            Prim.Box("Exhaust", b.model, new Vector3(0.18f, 0.35f, -0.4f), new Vector3(0.07f, 0.07f, 0.6f), chrome, false);
            Prim.Box("TailLamp", b.model, new Vector3(0, 0.82f, -0.62f), new Vector3(0.12f, 0.05f, 0.03f), MatLib.Emissive(new Color(0.4f, 0, 0), new Color(1f, 0.1f, 0.1f), 2f), false);
            var head = Prim.SpotLight(b.model, new Vector3(0, 0.9f, 0.85f), new Vector3(8, 0, 0), new Color(1f, 0.95f, 0.85f), 6f, 30f, 50f);
            head.transform.localRotation = Quaternion.Euler(8, 0, 0);
            b.seat = Prim.Group("SeatPoint", b.model, new Vector3(0, 0.88f, -0.2f));
            b.engine = root.gameObject.AddComponent<AudioSource>();
            b.engine.clip = AudioSynth.Get("engine"); b.engine.loop = true; b.engine.spatialBlend = 1f; b.engine.rolloffMode = AudioRolloffMode.Linear; b.engine.minDistance = 3f; b.engine.maxDistance = 45f; b.engine.volume = 0.35f * AudioManager.BusVolume(AudioBus.Sfx);
            b.engine.Play();
            return b;
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);
        public void SetHeading(float yawDeg) { yaw = yawDeg; transform.rotation = Quaternion.Euler(0, yawDeg, 0); }

        /// <summary>Kill the engine (end of the ride): no idle left running under the scenes that follow.</summary>
        public void EngineOff() { if (engine) engine.Stop(); engineOff = true; }
        public void EngineOn() { engineOff = false; if (engine && !engine.isPlaying) engine.Play(); }
        bool engineOff;

        static readonly Collider[] overlaps = new Collider[48];
        float crashCooldown;

        /// <summary>Would this move put the bike inside a vehicle? (Bike body is about 0.7 x 1.1 x 2 m.)</summary>
        bool HitsVehicle(Vector3 step)
        {
            if (step.sqrMagnitude < 1e-8f) return false;
            Vector3 dir = step.normalized;
            Vector3 c = transform.position + step + Vector3.up * 0.7f + dir * 0.1f;
            int n = Physics.OverlapBoxNonAlloc(c, new Vector3(0.35f, 0.55f, 1.0f), overlaps, Quaternion.LookRotation(dir), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (overlaps[i] && overlaps[i].GetComponentInParent<Riddler.World.Vehicle>()) return true;
            return false;
        }

        void Crash()
        {
            float impact = Mathf.Abs(speed);
            speed = -Mathf.Sign(speed) * Mathf.Min(3f, impact * 0.2f);   // bounce off
            if (crashCooldown > 0f || impact < 1.5f) return;
            crashCooldown = 0.8f;
            Shake(Mathf.Clamp01(impact / 15f) * 1.2f);
            AudioManager.Play3D("door", transform.position, Mathf.Clamp01(impact / 12f), 2f, 30f, 0.6f);
            AudioManager.Play3D("glass", transform.position, Mathf.Clamp01(impact / 20f) * 0.6f, 2f, 30f, 1.1f);
            AudioManager.Play3D("horn", transform.position + transform.forward * 2f, 0.7f, 3f, 40f, 1f);
        }

        public IEnumerator Brake(float time)
        {
            float s0 = speed;
            for (float t = 0; t < time; t += Time.deltaTime) { speed = Mathf.Lerp(s0, 0f, t / time); yield return null; }
            speed = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            crashCooldown -= dt;
            float throttle = 0f, steer = 0f; bool brake = false;
            if (controllable)
            {
                var kb = Keyboard.current; var gp = Gamepad.current;
                if (kb != null)
                {
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) throttle += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) throttle -= 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) steer -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) steer += 1f;
                    brake |= kb.spaceKey.isPressed;
                }
                if (gp != null)
                {
                    throttle += gp.rightTrigger.ReadValue() - gp.leftTrigger.ReadValue();
                    steer += gp.leftStick.ReadValue().x;
                    brake |= gp.buttonEast.isPressed;
                }
                if (autopilot)   // capture tests: ride down the road, weaving a little
                {
                    throttle = 1f;
                    float wantZ = Mathf.Sin(Time.time * 0.5f) * 0.4f;   // the centre line, clear of both lanes
                    // steer back toward the centre line: heading east that means turning left of 90 when south of it
                    float off = Mathf.Clamp((transform.position.z - roadZ - wantZ) * 6f, -25f, 25f);
                    float wantYaw = autopilotEast ? 90f + off : -90f - off;
                    steer = Mathf.Clamp(Mathf.DeltaAngle(yaw, wantYaw) / 20f, -1f, 1f);
                }
                throttle = Mathf.Clamp(throttle, -1f, 1f); steer = Mathf.Clamp(steer, -1f, 1f);
            }
            if (throttle > 0) speed = Mathf.Min(MaxSpeed, speed + Accel * throttle * dt);
            else if (throttle < 0) speed = Mathf.Max(-4f, speed + (speed > 0 ? -BrakeDecel : -Accel * 0.4f) * -throttle * dt);
            else speed = Mathf.MoveTowards(speed, 0f, Drag * dt);
            if (brake) speed = Mathf.MoveTowards(speed, 0f, BrakeDecel * 1.4f * dt);

            float grip = Mathf.Clamp(Mathf.Abs(speed) / 6f, 0.25f, 1f);
            yaw += steer * 75f * grip * dt * Mathf.Sign(speed == 0 ? 1 : speed);
            Vector3 step = Quaternion.Euler(0, yaw, 0) * Vector3.forward * speed * dt;
            if (HitsVehicle(step)) { Crash(); step = Vector3.zero; }
            Vector3 pos = transform.position + step;
            // keep to the road and pavements; scrape speed off against the edges
            if (Mathf.Abs(pos.z - roadZ) > 8.6f) { pos.z = roadZ + Mathf.Sign(pos.z - roadZ) * 8.6f; speed *= 0.985f; }
            if (pos.x > maxX) { pos.x = maxX; speed = 0; }
            if (pos.x < minX) { pos.x = minX; speed = 0; }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

            lean = Mathf.Lerp(lean, -steer * Mathf.Clamp01(Mathf.Abs(speed) / 12f) * 20f, dt * 5f);
            model.localRotation = Quaternion.Euler(0, 0, lean);
            bars.localRotation = Quaternion.Euler(0, steer * 18f, 0);
            float spin = speed / 0.32f * Mathf.Rad2Deg * dt;
            frontWheel.Rotate(Vector3.right, spin, Space.Self); backWheel.Rotate(Vector3.right, spin, Space.Self);
            if (engineOff) return;
            engine.pitch = 0.75f + Mathf.Abs(speed) / MaxSpeed * 1.3f;
            engine.volume = (0.3f + Mathf.Abs(speed) / MaxSpeed * 0.3f) * AudioManager.BusVolume(AudioBus.Sfx);
        }

        void LateUpdate()
        {
            if (!cameraActive || !cam) return;
            float dt = Time.deltaTime;
            Vector3 fwd = transform.forward;
            Vector3 want = transform.position - fwd * 5.2f + Vector3.up * 2.2f;
            cam.transform.position = Vector3.SmoothDamp(cam.transform.position, want, ref camVel, 0.18f);
            var look = Quaternion.LookRotation(transform.position + fwd * 5f + Vector3.up * 1.0f - cam.transform.position);
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.5f);
            var jitter = Quaternion.Euler((Mathf.PerlinNoise(Time.time * 25f, 1f) - 0.5f) * shake * 6f, (Mathf.PerlinNoise(Time.time * 25f, 2f) - 0.5f) * shake * 6f, 0);
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, look, dt * 8f) * jitter;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58f + Mathf.Abs(speed) * 0.7f, dt * 3f);
        }
    }

    // ====================================================================== UI

    /// <summary>The ten-minute countdown: born big in the centre, then it settles in the top right.</summary>
    public class Countdown : MonoBehaviour
    {
        Text text, label;
        RectTransform box;
        Image back;
        float shown, flash, lastSecond = -1;
        bool expired, defused;

        public static Countdown Create()
        {
            var c = UIFactory.Canvas("[Countdown]", 960);
            var cd = c.gameObject.AddComponent<Countdown>();
            cd.box = UIFactory.Rect("Timer", c.transform);
            cd.box.anchorMin = cd.box.anchorMax = cd.box.pivot = new Vector2(0.5f, 0.5f);
            cd.box.sizeDelta = new Vector2(300, 110);
            cd.back = UIFactory.Panel(cd.box, "Back", new Color(0, 0, 0, 0.55f));
            cd.back.rectTransform.Stretch();
            cd.label = UIFactory.Label(cd.box, "DETONATION IN", 18, new Color(1f, 0.6f, 0.5f), Fonts.UI);
            cd.label.alignment = TextAnchor.UpperCenter; cd.label.rectTransform.Stretch(0, 0, 0, 6);
            cd.text = UIFactory.Label(cd.box, "10:00", 64, Color.white, Fonts.UI);
            cd.text.alignment = TextAnchor.LowerCenter; cd.text.rectTransform.Stretch(0, 4, 0, 0);
            cd.text.font = Fonts.Mono ? Fonts.Mono : Fonts.UI;
            c.gameObject.SetActive(false);
            return cd;
        }

        public void Show(float seconds)
        {
            gameObject.SetActive(true);
            Set(seconds);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero; box.localScale = Vector3.one * 2.2f;
            AudioManager.Instance.Play2D("heartbeat", 0.6f);
            shown = 0f;
            ToCorner();
        }

        bool cornered;
        public void ToCorner()
        {
            if (!gameObject.activeSelf || cornered) return;
            cornered = true;
            StartCoroutine(Slide());
        }

        IEnumerator Slide()
        {
            yield return new WaitForSeconds(Mathf.Max(0f, 2.6f - shown));
            // re-anchor to the top right without a jump, then glide there
            Vector2 parent = ((RectTransform)box.parent).rect.size;
            Vector2 start = new Vector2(-parent.x * 0.5f, -parent.y * 0.5f);
            box.anchorMin = box.anchorMax = new Vector2(1, 1); box.pivot = new Vector2(1, 1);
            Vector2 from = start + new Vector2(150f * 2.2f, 55f * 2.2f), to = new Vector2(-24f, -20f);
            for (float t = 0; t < 1.1f; t += Time.unscaledDeltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, t / 1.1f);
                box.anchoredPosition = Vector2.Lerp(from, to, u);
                box.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, u);
                yield return null;
            }
            box.anchoredPosition = to; box.localScale = Vector3.one;
        }

        public void Set(float seconds)
        {
            int s = Mathf.CeilToInt(seconds);
            text.text = $"{s / 60:00}:{s % 60:00}";
            if (!expired && !defused && s != lastSecond && s <= 30 && s > 0) AudioManager.Instance.Play2D("heartbeat", 0.4f);
            lastSecond = s;
        }

        public void Flash() => flash = 1f;
        public void Expired() { expired = true; label.text = "DETONATION"; }
        public void Defused() { defused = true; label.text = "NETWORK OFFLINE"; }
        public void Hide() => gameObject.SetActive(false);

        void Update()
        {
            shown += Time.unscaledDeltaTime;
            flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 2f);
            int s = lastSecond < 0 ? 600 : (int)lastSecond;
            Color c = defused ? new Color(0.4f, 1f, 0.55f)
                : expired ? (Mathf.Repeat(Time.unscaledTime, 0.5f) < 0.25f ? Color.red : Color.white)
                : s <= 60 ? Color.Lerp(Color.white, new Color(1f, 0.2f, 0.15f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                : Color.white;
            text.color = Color.Lerp(c, new Color(1f, 0.15f, 0.1f), flash);
            back.color = new Color(flash * 0.5f, 0, 0, 0.55f);
        }
    }

    /// <summary>Objective line, controls hint, white flashes and the warm memory tint.</summary>
    public class FinaleFX : MonoBehaviour
    {
        Text objective, controls;
        Image flash, memory;

        public static FinaleFX Create()
        {
            var c = UIFactory.Canvas("[Finale FX]", 940);
            var f = c.gameObject.AddComponent<FinaleFX>();
            f.memory = UIFactory.Panel(c.transform, "MemoryTint", new Color(1f, 0.75f, 0.45f, 0f)); f.memory.rectTransform.Stretch(); f.memory.raycastTarget = false;
            f.flash = UIFactory.Panel(c.transform, "Flash", new Color(1, 1, 1, 0)); f.flash.rectTransform.Stretch(); f.flash.raycastTarget = false;
            f.objective = UIFactory.Label(c.transform, "", 24, UIFactory.OffWhite, Fonts.UI);
            f.objective.alignment = TextAnchor.LowerCenter; f.objective.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 70), new Vector2(0, 110));
            f.controls = UIFactory.Label(c.transform, "W / S  throttle and brake      A / D  steer      SPACE  hard brake", 16, UIFactory.Dim, Fonts.UI);
            f.controls.alignment = TextAnchor.LowerCenter; f.controls.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 40), new Vector2(0, 66));
            f.controls.gameObject.SetActive(false);
            return f;
        }

        public void SetObjective(string text, bool on) { objective.text = text; objective.gameObject.SetActive(on); }
        public void Controls(bool on) => controls.gameObject.SetActive(on);
        public void Memory(bool on) => memory.color = new Color(1f, 0.75f, 0.45f, on ? 0.1f : 0f);

        public IEnumerator Flash(Color c, float up, float down)
        {
            for (float t = 0; t < up; t += Time.deltaTime) { flash.color = new Color(c.r, c.g, c.b, t / up); yield return null; }
            for (float t = 0; t < down; t += Time.deltaTime) { flash.color = new Color(c.r, c.g, c.b, 1f - t / down); yield return null; }
            flash.color = new Color(c.r, c.g, c.b, 0f);
        }
    }

    /// <summary>
    /// The detonator network terminal: three locks, each answerable from what is on the screen.
    /// Wrong answers cost 30 seconds; a hint costs 15.
    /// </summary>
    public class DetonatorConsole : MonoBehaviour
    {
        class Lock { public string name, data, question, hint; public string[] answers; public bool open; }

        FinaleDirector director;
        Lock[] locks;
        int current;
        Text[] lockLabels;
        Text data, question, feedback, log;
        InputField input;
        RectTransform panel;
        float shake;
        readonly List<string> logLines = new List<string>();

        public static DetonatorConsole Create(FinaleDirector d)
        {
            var c = UIFactory.Canvas("[Detonator Console]", 900);
            var con = c.gameObject.AddComponent<DetonatorConsole>();
            con.director = d;
            con.Build(c.transform);
            return con;
        }

        void Build(Transform root)
        {
            locks = new[]
            {
                new Lock
                {
                    name = "LOCK 1  -  SIGNAL RELAY",
                    data =
                        "PROCESS MONITOR  //  tcc-core-01\n\n" +
                        "PID     PROCESS             CPU     NETWORK\n" +
                        "1180    svchost.exe         0.4%    -\n" +
                        "2034    signal_ui.exe       2.1%    192.168.10.4:443\n" +
                        "3317    cctv_feed.exe       7.8%    10.0.4.22:554  (stream)\n" +
                        "4471    sig_relay.exe       0.9%    UDP -> 39 junctions, every 3.0 s\n" +
                        "5520    backup_agent.exe    0.1%    10.0.9.1:22\n" +
                        "6093    tcc_watchdog.exe    0.3%    127.0.0.1:9000",
                    question = "Which process ID relays the blast signal to the junctions?",
                    hint = "The bombs go off every three seconds. Which process sends something every three seconds?",
                    answers = new[] { "4471", "sig_relay.exe", "sig_relay" }
                },
                new Lock
                {
                    name = "LOCK 2  -  SHUTDOWN PHRASE",
                    data =
                        "SHUTDOWN PHRASE  (encrypted)\n\n" +
                        "        W K H   F L W B   U H P H P E H U V\n\n" +
                        "note left in the config file:\n" +
                        "  \"Rome's general is back, Detective. The key is the time between my gifts.\"",
                    question = "Decrypt the shutdown phrase.",
                    hint = "It's a Caesar cipher. The gifts come every 3 seconds: shift every letter back by 3 (W -> T).",
                    answers = new[] { "THE CITY REMEMBERS" }
                },
                new Lock
                {
                    name = "LOCK 3  -  MASTER PASSWORD",
                    data =
                        "MASTER PASSWORD\n\n" +
                        "password hint (set by the administrator):\n" +
                        "  \"The only one who ever solved my riddles before you.\"\n" +
                        "  \"He was five. He loved puzzles.\"\n\n" +
                        "recovered from swap memory:\n" +
                        "  01000001 01001100 01001001",
                    question = "Enter the master password.",
                    hint = "Think of what the Riddler told you on the rooftop about his son. Or decode the binary: 65 76 73.",
                    answers = new[] { "ALI" }
                }
            };

            panel = UIFactory.Rect("Console", root);
            panel.anchorMin = new Vector2(0.12f, 0.1f); panel.anchorMax = new Vector2(0.88f, 0.86f); panel.offsetMin = panel.offsetMax = Vector2.zero;
            var bg = UIFactory.Panel(panel, "Back", new Color(0.01f, 0.04f, 0.02f, 0.93f)); bg.rectTransform.Stretch();
            var border = UIFactory.Panel(panel, "Top", new Color(0.3f, 0.9f, 0.45f, 0.9f)); border.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -4), Vector2.zero);
            var green = new Color(0.4f, 1f, 0.55f);
            var title = UIFactory.Label(panel, "TRAFFIC CONTROL CENTRE  //  DETONATOR NETWORK", 24, green, Fonts.Mono);
            title.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -52), new Vector2(-24, -12));

            lockLabels = new Text[locks.Length];
            for (int i = 0; i < locks.Length; i++)
            {
                lockLabels[i] = UIFactory.Label(panel, "", 18, UIFactory.Dim, Fonts.Mono);
                lockLabels[i].rectTransform.Place(new Vector2(0, 1), new Vector2(0.3f, 1), new Vector2(24, -100 - i * 34), new Vector2(0, -70 - i * 34));
            }
            log = UIFactory.Label(panel, "", 14, new Color(1f, 0.45f, 0.35f), Fonts.Mono);
            log.alignment = TextAnchor.LowerLeft;
            log.rectTransform.Place(new Vector2(0, 0), new Vector2(0.3f, 1), new Vector2(24, 24), new Vector2(0, -210));

            data = UIFactory.Label(panel, "", 18, green, Fonts.Mono);
            data.alignment = TextAnchor.UpperLeft;
            data.rectTransform.Place(new Vector2(0.31f, 0.36f), new Vector2(1, 1), new Vector2(0, 0), new Vector2(-24, -70));
            question = UIFactory.Label(panel, "", 20, UIFactory.OffWhite, Fonts.UI);
            question.alignment = TextAnchor.UpperLeft;
            question.rectTransform.Place(new Vector2(0.31f, 0.24f), new Vector2(1, 0.34f), Vector2.zero, new Vector2(-24, 0));
            input = UIFactory.Input(panel, "type your answer and press Enter", 22, true);
            input.GetComponent<RectTransform>().Place(new Vector2(0.31f, 0.13f), new Vector2(0.78f, 0.22f), Vector2.zero, Vector2.zero);
            input.onEndEdit.AddListener(s => { if (Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame)) Submit(); });
            var submit = UIFactory.Button(panel, "SUBMIT", Submit, 20);
            submit.GetComponent<RectTransform>().Place(new Vector2(0.8f, 0.13f), new Vector2(0.9f, 0.22f), Vector2.zero, Vector2.zero);
            var hint = UIFactory.Button(panel, "HINT (-15s)", ShowHint, 16);
            hint.GetComponent<RectTransform>().Place(new Vector2(0.91f, 0.13f), new Vector2(1f, 0.22f), Vector2.zero, new Vector2(-24, 0));
            feedback = UIFactory.Label(panel, "", 18, UIFactory.Amber, Fonts.UI);
            feedback.alignment = TextAnchor.UpperLeft;
            feedback.rectTransform.Place(new Vector2(0.31f, 0.02f), new Vector2(1, 0.12f), Vector2.zero, new Vector2(-24, 0));
            Show();
        }

        void Show()
        {
            for (int i = 0; i < locks.Length; i++)
            {
                lockLabels[i].text = (locks[i].open ? "[ OPEN ]  " : i == current ? "[  >>  ]  " : "[LOCKED]  ") + locks[i].name.Split('-')[0].Trim();
                lockLabels[i].color = locks[i].open ? new Color(0.4f, 1f, 0.55f) : i == current ? UIFactory.OffWhite : UIFactory.Dim;
            }
            var l = locks[current];
            data.text = l.data;
            question.text = l.name + "\n" + l.question;
            input.text = "";
            input.ActivateInputField();
        }

        void Submit()
        {
            if (current >= locks.Length) return;
            var l = locks[current];
            string a = Riddler.Puzzles.PuzzleInstance.Normalize(input.text);
            if (string.IsNullOrEmpty(a)) return;
            if (l.answers.Any(x => Riddler.Puzzles.PuzzleInstance.Normalize(x) == a))
            {
                l.open = true;
                AudioManager.Instance.Play2D("success", 0.7f);
                feedback.color = new Color(0.4f, 1f, 0.55f);
                current++;
                if (current >= locks.Length)
                {
                    feedback.text = "ALL LOCKS OPEN.  DETONATOR NETWORK OFFLINE.";
                    data.text = "\n\n        ALL 39 JUNCTIONS: SAFE\n        BLAST SIGNAL: TERMINATED";
                    question.text = "";
                    input.interactable = false;
                    for (int i = 0; i < locks.Length; i++) { lockLabels[i].text = "[ OPEN ]  " + locks[i].name.Split('-')[0].Trim(); lockLabels[i].color = new Color(0.4f, 1f, 0.55f); }
                    StartCoroutine(Done());
                    return;
                }
                feedback.text = l.name.Split('-')[0].Trim() + " OPEN.";
                Show();
            }
            else
            {
                AudioManager.Instance.Play2D("error", 0.7f);
                director.Penalty(FinaleDirector.WrongAnswerPenalty);
                feedback.color = new Color(1f, 0.4f, 0.3f);
                feedback.text = "ACCESS DENIED.  -30 SECONDS";
                shake = 0.5f;
                input.text = ""; input.ActivateInputField();
            }
        }

        void ShowHint()
        {
            if (current >= locks.Length) return;
            director.Penalty(FinaleDirector.HintCost);
            feedback.color = UIFactory.Amber;
            feedback.text = "HINT: " + locks[current].hint;
            input.ActivateInputField();
        }

        IEnumerator Done()
        {
            yield return new WaitForSeconds(1.6f);
            director.ConsoleSolved();
        }

        public void Shake() => shake = Mathf.Max(shake, 0.35f);

        public void Log(string line)
        {
            logLines.Add(line);
            if (logLines.Count > 8) logLines.RemoveAt(0);
            if (log) log.text = string.Join("\n", logLines);
        }

        void Update()
        {
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime);
            if (panel) panel.anchoredPosition = shake > 0 ? new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * shake * 14f : Vector2.zero;
        }
    }

    /// <summary>The end of the run: YOU LOST, and the way back to the main menu.</summary>
    public static class YouLostPanel
    {
        public static void Show(Action mainMenu)
        {
            var c = UIFactory.Canvas("[You Lost]", 1100);   // above the screen fader (1000)
            var bg = UIFactory.Panel(c.transform, "Back", new Color(0, 0, 0, 0.92f)); bg.rectTransform.Stretch();
            var title = UIFactory.Label(c.transform, "YOU LOST", 110, new Color(0.85f, 0.12f, 0.1f), Fonts.Title);
            title.alignment = TextAnchor.MiddleCenter; title.rectTransform.Place(new Vector2(0, 0.55f), new Vector2(1, 0.8f), Vector2.zero, Vector2.zero);
            var sub = UIFactory.Label(c.transform, "Karachi fell before the last question was answered.\nThe investigation ends here.", 24, UIFactory.OffWhite, Fonts.UI);
            sub.alignment = TextAnchor.UpperCenter; sub.rectTransform.Place(new Vector2(0, 0.38f), new Vector2(1, 0.54f), Vector2.zero, Vector2.zero);
            var b = UIFactory.Button(c.transform, "MAIN MENU", mainMenu, 28);
            b.GetComponent<RectTransform>().Box(new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(280, 64));
            var cg = c.gameObject.AddComponent<CanvasGroup>(); cg.alpha = 0f;
            c.gameObject.AddComponent<FadeIn>();
        }

        class FadeIn : MonoBehaviour
        {
            CanvasGroup g;
            void Awake() => g = GetComponent<CanvasGroup>();
            void Update() { if (g.alpha < 1f) g.alpha = Mathf.Min(1f, g.alpha + Time.unscaledDeltaTime * 0.8f); }
        }
    }
}
