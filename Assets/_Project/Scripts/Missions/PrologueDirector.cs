using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.Interaction;
using Riddler.Player;
using Riddler.Puzzles;
using Riddler.UI;
using Riddler.Util;
using Riddler.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Riddler.Missions
{
    /// <summary>
    /// Missions 1-4: the opening cinematic in the detective's apartment (Sub-Inspector Bilal brings
    /// the news), the daughter's photograph, the Riddler's first message on the laptop, riddle 1
    /// (EXIF location), the walk through Saddar to that landmark, the shifted letter and riddle 2.
    /// Objective steps are saved in RunState.objectiveStep so Continue resumes correctly.
    /// </summary>
    public class PrologueDirector : MonoBehaviour
    {
        // objective steps
        // 5 = the case opens up (riddles 3-20, one at a time on the laptop), 6 = all 20 solved: the rooftop,
        // 7 = case closed (the finale was won)
        const int StepPhoto = 0, StepLaptop = 1, StepSolveR1 = 2, StepGoToLandmark = 3, StepSolveR2 = 4, StepChapterDone = 5,
                  StepConfront = 6, StepCaseClosed = 7;

        Transform world;
        Apartment apt;
        CityBlock city;
        PlayerController player;
        PlayerCamera playerCam;
        CinematicCamera cineCam;
        CinematicRunner runner;
        CineKit kit;
        ComputerUI computer;
        AudioSource rainLoop, trafficLoop, laptopSpeaker;
        HumanoidRig officer;
        bool preview;
        int computerClosedFrame = -10;
        GameManager gm;
        RunState Run => gm.Run;

        static readonly Vector3 ApartmentOrigin = new Vector3(0, 0, -170);

        void Start()
        {
            gm = GameManager.Instance;
            preview = gm.CinematicPreviewRequested;
            gm.CinematicPreviewRequested = false;
            gm.Fader.Set(1f);
            InputLock.GameplayCursor = true;
            InputLock.ApplyCursor();

            world = new GameObject("World").transform;
            Atmosphere.Setup(LightPreset.RainyNight, world);
            var q = gm.Settings.quality;
            apt = ApartmentBuilder.Build(world, ApartmentOrigin);
            city = CityBuilder.Build(world, q);

            var cam = Atmosphere.CreateCamera(null, apt.playerStart + new Vector3(0, 1.6f, 1.5f), Vector3.zero);
            playerCam = cam.gameObject.AddComponent<PlayerCamera>();
            cineCam = cam.gameObject.AddComponent<CinematicCamera>();
            cineCam.enabled = false;
            kit = new CineKit(this, cineCam);
            runner = gameObject.AddComponent<CinematicRunner>();

            player = PlayerController.Spawn(world, apt.playerStart, apt.playerYaw);
            playerCam.Attach(player);
            HUD.Create(player);
            PauseMenu.Create();
            computer = ComputerUI.Create();
            computer.AvailableRiddles = AvailableRiddles;
            RainFX.Create(cam.transform, q == QualityTier.Low ? 1500 : q == QualityTier.Medium ? 2600 : 3800, world);
            rainLoop = AudioManager.Instance.PlayLoop("rain", 0.35f);
            laptopSpeaker = apt.laptop.gameObject.AddComponent<AudioSource>();
            laptopSpeaker.spatialBlend = 0.5f; laptopSpeaker.minDistance = 1.5f;

            // the backpack: worn from the start; the laptop goes into it once riddle 1 is solved
            carry = LaptopCarry.Create(player);
            carry.homeSpot = apt.laptop;   // at home it goes back where it always sits
            if (Run.objectiveStep >= StepGoToLandmark) apt.laptop.gameObject.SetActive(false);

            WireInteractions();
            GameEvents.RiddleSolved += OnRiddleSolved;

            // the city investigation: venues, workers, the bike, the other districts
            investigation = gameObject.AddComponent<Investigation>();
            investigation.Init(world, q, city, player, playerCam, kit, runner, EnterCine, ExitCine);
            investigation.OnHandoff = OnHandoff;

            if (preview || !Run.openingSeen) PlayOpening();
            else
            {
                ResumeObjective();
                StartCoroutine(gm.Fader.FadeTo(0f, 1.2f));
                AudioManager.Instance.PlayMusic("music_suspense", 0.35f);
                // continuing a run whose riddles are all solved (or already at the rooftop): straight on
                if (Run.objectiveStep >= StepSolveR1 && Run.objectiveStep < StepCaseClosed && AllSolved()) StartCoroutine(ToTheRooftop());
            }
        }

        void OnDestroy() => GameEvents.RiddleSolved -= OnRiddleSolved;

        Investigation investigation;
        LaptopCarry carry;
        /// <summary>The laptop is in the backpack (it leaves the desk once riddle 1 is solved).</summary>
        bool LaptopPacked => !apt.laptop.gameObject.activeSelf;
        bool InFlat => player.transform.position.z < -100f;

        // ---- the trail: riddle n is in the detective's hands once its envelope has been handed over

        static string EnvelopeKey(int n) => n == 2 ? "R02_letter" : $"R{n:00}_envelope";
        bool HasEnvelope(int n) => n == 1 ? Run.objectiveStep >= StepSolveR1 : Run.HasEvidence(EnvelopeKey(n));
        int FirstUnsolved() { for (int r = 1; r <= 20; r++) if (!Run.IsSolved(r)) return r; return 0; }
        /// <summary>The riddle being worked on (0 when the detective is travelling or all are solved).</summary>
        int CurrentRiddle() { int n = FirstUnsolved(); return n > 0 && HasEnvelope(n) ? n : 0; }
        /// <summary>The lead being followed, or null.</summary>
        Lead CurrentLead() { int n = FirstUnsolved(); return n > 1 && !HasEnvelope(n) ? gm.Puzzles.LeadFor(n - 1) : null; }

        IEnumerable<int> AvailableRiddles()
        {
            var list = new List<int>();
            for (int n = 1; n <= 20; n++) if (Run.IsSolved(n) || HasEnvelope(n)) list.Add(n);
            return list;
        }

        // ================================================================== gameplay

        void WireInteractions()
        {
            apt.photoInteract.onInteract = _ => { if (!runner.IsPlaying) PlayPhotoMoment(); };
            apt.laptopInteract.onInteract = _ =>
            {
                if (runner.IsPlaying) return;
                if (Run.objectiveStep <= StepLaptop) PlayFirstMessage();
                else OpenLaptop();
            };
            apt.exitInteract.onInteract = _ => StartCoroutine(GoToStreet());
            if (city.apartmentDoor) city.apartmentDoor.onInteract = _ => StartCoroutine(GoToApartment());
        }

        void SetStep(int step)
        {
            Run.objectiveStep = Mathf.Max(Run.objectiveStep, step);
            int cur = FirstUnsolved();
            Run.missionIndex = step >= StepConfront ? 23 : step >= StepSolveR1 && cur > 0 ? MissionIndexFor(cur) : step >= StepLaptop ? 1 : 0;
            gm.SaveRun();
            ResumeObjective();
        }

        void ResumeObjective()
        {
            string text;
            switch (Run.objectiveStep)
            {
                case StepPhoto: text = "Look at Hania's photograph on your desk."; break;
                case StepLaptop: text = "Something just arrived on your laptop. Check it."; break;
                case StepSolveR1: case StepGoToLandmark: case StepSolveR2: case StepChapterDone:
                {
                    var lead = CurrentLead();
                    int n = CurrentRiddle();
                    if (lead != null)
                    {
                        investigation.SetDestination(lead);
                        text = investigation.TrailObjective;
                    }
                    else
                    {
                        investigation.SetDestination(null);
                        if (n == 1) text = "Riddle 1: find where the Riddler's photograph was taken.  [L] Laptop";
                        else if (n > 0)
                        {
                            var mi = MissionFor(n);
                            text = $"{(mi != null ? $"Mission {mi.number}: " : "")}Riddle {n} - {PuzzleFactory.Titles[n]}. Read the Riddler's note on your laptop.  [L] Laptop   ({Run.solvedRiddles.Count}/20 solved)";
                        }
                        else text = "Twenty answers. One man. Go to the rooftop and face the Riddler.";
                    }
                    break;
                }
                case StepConfront: text = "Twenty answers. One man. Go to the rooftop and face the Riddler."; break;
                default: text = "Case closed. The Riddler is behind bars.  Main Menu > New Game starts a new case with a new seed."; break;
            }
            GameEvents.RaiseObjective(text);
        }

        static MissionInfo MissionFor(int riddle) => MissionCatalog.All.FirstOrDefault(m => m.riddle == riddle);
        static int MissionIndexFor(int riddle) { var m = MissionFor(riddle); return m != null ? m.number - 1 : 22; }
        bool AllSolved() { for (int r = 1; r <= 20; r++) if (!Run.IsSolved(r)) return false; return true; }

        Landmark R1Landmark() => KarachiLocations.Get(gm.Puzzles.Get(1).data["location"]);

        static string Directions(string id)
        {
            switch (id)
            {
                case "empress": return "east along the main road, north side, under the clock tower";
                case "bolton": return "west along the main road, north side, under the old arcade";
                case "frere": return "east along the main road, south side, past the lawn";
                case "burns": return "north through the lit gate at the junction";
            }
            return "follow the main road";
        }

        void OnRiddleSolved(int r)
        {
            if (Run.objectiveStep >= StepConfront) return;
            if (AllSolved()) { StartCoroutine(ToTheRooftop()); return; }
            var lead = gm.Puzzles.LeadFor(r);
            if (lead == null) return;
            SetStep(r == 1 ? StepGoToLandmark : StepChapterDone);
            string where = lead.venue.district == "saddar" ? "Saddar" : CaseRoute.DistrictById(lead.venue.district).name;
            GameEvents.Notify(r == 1 ? "LOCATION IDENTIFIED" : $"RIDDLE {r} SOLVED",
                lead.kind == LeadKind.Person ? $"The trail leads to {lead.person.name} - {lead.venue.name}, {where}." : $"The trail leads to {lead.venue.name}, {where}.");
            if (r == 2) StartCoroutine(AfterR2());
        }

        IEnumerator AfterR2()
        {
            while (ComputerUI.IsOpen) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return DialoguePlayer.Say("GM_D02", player.Rig);
        }

        /// <summary>A worker or a witness has handed over the envelope that follows riddle n.</summary>
        void OnHandoff(int n)
        {
            int next = n + 1;
            var lead = gm.Puzzles.LeadFor(n);
            var how = lead != null ? lead.delivery : Delivery.Envelope;
            string place = lead != null ? lead.venue.name : "";
            string label = next == 2 ? "The Riddler's shifted letter"
                : how == Delivery.Wall ? $"Riddle {next}, painted on the wall at {place} (photographed)"
                : how == Delivery.Body ? $"Riddle {next}: the letter in the dead man's hand outside {place}"
                : how == Delivery.Building ? $"Riddle {next}: the letter left in the room upstairs at {place}"
                : $"The Riddler's envelope: riddle {next}";
            gm.CollectEvidence(EnvelopeKey(next), label);
            SetStep(next == 2 ? StepSolveR2 : StepChapterDone);
            string title = how == Delivery.Wall ? "WRITTEN ON THE WALL" : how == Delivery.Body ? "THE DEAD MAN'S LETTER" : how == Delivery.Building ? "THE ROOM UPSTAIRS" : "ENVELOPE";
            GameEvents.Notify(title, $"Riddle {next}: {PuzzleFactory.Titles[next]}.  [L] take out your laptop");
            if (next == 2) StartCoroutine(Recorder());
        }

        IEnumerator Recorder()
        {
            // a cheap voice recorder was taped inside the first envelope
            yield return new WaitForSeconds(0.8f);
            yield return DialoguePlayer.SayFrom("GM_R02", player.Rig.voice);
        }

        bool goingToRooftop;

        /// <summary>
        /// All twenty riddles are solved. Riddle 20's message puts the Riddler on the roof of Universal Heights in
        /// Gulistan-e-Johar: the detective phones Sub-Inspector Bilal, Bilal's car races there with its siren on,
        /// his team goes up the stairs, and the rooftop confrontation begins.
        /// </summary>
        IEnumerator ToTheRooftop()
        {
            if (goingToRooftop) yield break;
            goingToRooftop = true;
            while (ComputerUI.IsOpen || carry.Busy || runner.IsPlaying) yield return null;
            SetStep(StepConfront);
            GameEvents.Notify("RIDDLE 20 SOLVED", "The rooftop of Universal Heights, Gulistan-e-Johar. He is waiting for you there.");
            yield return new WaitForSeconds(1.5f);
            if (investigation.Riding) investigation.Dismount();
            bool done = false;
            runner.Play(PoliceCall(), () => done = true, null);
            while (!done) yield return null;
            InputLock.Lock("travel", false);
            if (gm.Fader) yield return gm.Fader.FadeTo(1f, 0.4f);
            InputLock.Unlock("travel");
            if (siren) AudioManager.Instance.StopLoop(siren);
            AudioManager.Instance.StopMusic();
            gm.LoadScene(SceneIds.Confrontation);
        }

        AudioSource siren;
        /// <summary>Tests: the police car of the rush to Universal Heights (null outside it).</summary>
        public static Transform PoliceCar { get; private set; }

        IEnumerator PoliceCall()
        {
            EnterCine();
            var det = player.Rig; var dA = det.GetComponent<HumanoidAnimator>();
            AudioManager.Instance.PlayMusic("music_suspense", 0.55f);

            // ---- the set in Gulistan-e-Johar: Bilal beside his car at the chowrangi, the tower up the side street
            var johar = investigation.ShowDistrict("johar");
            Vector3 o = johar.root.position;
            var car = PoliceCarProp(world);
            PoliceCar = car;
            car.position = o + new Vector3(70f, 0, 3.2f); car.rotation = Quaternion.Euler(0, -90, 0);
            var bilal = CineKit.Actor(CharacterCatalog.Officer(), world, o + new Vector3(68.5f, 0.16f, 7.0f), 180f);
            var bA = CineKit.Anim(bilal);
            var men = new[]
            {
                CineKit.Actor(CharacterCatalog.Officer(), world, o + new Vector3(66f, 0.16f, 7.4f), 160f),
                CineKit.Actor(CharacterCatalog.Officer(), world, o + new Vector3(67f, 0.16f, 8.2f), 200f),
            };
            foreach (var m in men) m.gameObject.name = "Constable";
            var phoneD = Prim.Box("Phone", null, Vector3.zero, new Vector3(0.072f, 0.15f, 0.009f), MatLib.Lit(Prim.Hex("111214"), 0.85f, 0.3f), false).transform;
            var phoneB = Prim.Box("Phone", null, Vector3.zero, new Vector3(0.072f, 0.15f, 0.009f), MatLib.Lit(Prim.Hex("111214"), 0.85f, 0.3f), false).transform;
            if (det.rHand) CineKit.Attach(phoneD, det.rHand, new Vector3(0, -0.07f, 0.03f), new Vector3(0, 90, 0));
            if (bilal.rHand) CineKit.Attach(phoneB, bilal.rHand, new Vector3(0, -0.07f, 0.03f), new Vector3(0, 90, 0));

            // 1. He calls Bilal.
            dA.gesture = Gesture.Phone; dA.expression = Expression.Determined;
            kit.Close(det, 1.0f, 25f, 0f, 34f);
            AudioManager.Instance.Play2D("click", 0.5f, 1.4f);
            yield return new WaitForSeconds(0.8f);
            yield return DialoguePlayer.Say("PH_D01", det, true, true);
            // 2. Bilal, by his car at Johar Chowrangi.
            bA.gesture = Gesture.Phone; bA.expression = Expression.Shocked;
            kit.Close(bilal, 1.1f, -25f, 0f, 36f);
            yield return DialoguePlayer.Say("PH_O01", bilal, true, true);
            dA.expression = Expression.Rage;
            kit.Close(det, 0.85f, 15f, 0f, 32f);
            yield return DialoguePlayer.Say("PH_D02", det, true, true);
            bA.expression = Expression.Determined;
            kit.TwoShot(bilal, men[0], 3.2f, 1f, 42f);
            yield return DialoguePlayer.Say("PH_O02", bilal, true, true);

            // 3. Sirens on: the car tears down University Road and up the side street to the tower.
            bA.gesture = Gesture.None;
            foreach (var r in new[] { bilal, men[0], men[1] }) r.gameObject.SetActive(false);   // in the car
            siren = AudioManager.Instance.PlayLoop("siren", 0.55f, car, 1f, 140f);
            StartCoroutine(Flash(car));
            Vector3 corner = o + new Vector3(0f, 0, 3.2f), end = o + new Vector3(0f, 0, 52.5f);
            var drive = StartCoroutine(Drive(car, new[] { car.position, o + new Vector3(8f, 0, 3.2f), corner + new Vector3(0, 0, 4f), o + new Vector3(0, 0, 20f), end }, 22f));
            // chase camera behind and beside the car, lights flashing
            for (float t = 0; t < 3.2f; t += Time.deltaTime)
            {
                cineCam.Cut(car.position - car.forward * 7.5f + car.right * 2.2f + Vector3.up * 2.0f, car.position + car.forward * 6f + Vector3.up * 0.8f, 52f);
                yield return null;
            }
            AudioManager.Play3D("whoosh", car.position, 0.8f);
            // 4. Universal Heights at the end of the side street: the car brakes in the forecourt, Bilal's team runs in.
            var tower = johar.landmarks.TryGetValue("universal", out var ent) ? ent : null;
            var roofSpot = johar.landmarks.TryGetValue("universal_roof", out var rs) ? rs.position : end + new Vector3(0, 45, 12);
            Vector3 entrance = tower ? tower.position : end + new Vector3(0, 0, 8);
            cineCam.Move(o + new Vector3(5.5f, 1.7f, 22f), entrance + Vector3.up * 2.5f, o + new Vector3(4.5f, 1.6f, 34f), entrance + Vector3.up * 1.8f, 5f, 50f, 46f);
            while (Vector3.Distance(car.position, end) > 0.3f) yield return null;
            AudioManager.Play3D("horn", car.position, 0.3f, 2f, 40f, 0.7f);
            Vector3 door = entrance;
            for (int i = 0; i < 3; i++)
            {
                var r = i == 0 ? bilal : men[i - 1];
                r.gameObject.SetActive(true);
                r.transform.position = car.position + car.right * (i == 0 ? -1.3f : 1.3f) + car.forward * (i == 2 ? -1.2f : 0.3f) + Vector3.up * 0.12f;
                CineKit.Face(r, door);
                kit.Par(CineKit.Walk(r, 4.2f + i * 0.3f, r.transform.position, door + Vector3.right * (i - 1) * 0.8f));
            }
            bA.gesture = Gesture.Point; bA.expression = Expression.Angry;
            yield return DialoguePlayer.Say("PH_O03", bilal);
            yield return new WaitForSeconds(0.6f);
            // up the face of the tower to the roof where he waits
            cineCam.MoveTo(o + new Vector3(3f, 1.6f, 30f), roofSpot + Vector3.up * 2f, 4.5f, 44f);
            yield return CinematicUI.Instance.TitleCard("UNIVERSAL HEIGHTS", "Gulistan-e-Johar  -  the roof", 2.4f, 0.8f);
            yield return gm.Fader.FadeTo(1f, 1.0f);
            StopCoroutine(drive);
            foreach (var p in new[] { phoneD, phoneB }) if (p) Destroy(p.gameObject);
        }

        /// <summary>A Sindh Police car: white saloon, blue stripe, POLICE on the doors and a red-blue light bar.</summary>
        static Transform PoliceCarProp(Transform parent)
        {
            var car = VehicleBuilder.Build(parent, 1, new System.Random(1122)).transform;
            car.name = "PoliceCar";
            var white = MatLib.Lit(Prim.Hex("E8EAEC"), 0.85f, 0.3f);
            foreach (var n in new[] { "Body", "Roof" }) { var c = car.Find(n); if (c) c.GetComponent<Renderer>().sharedMaterial = white; }
            Prim.Box("Stripe", car, new Vector3(0, 0.62f, 0), new Vector3(1.77f, 0.14f, 4.32f), MatLib.Lit(Prim.Hex("1E3C8C"), 0.6f), false);
            Prim.Box("LightBar", car, new Vector3(0, 1.6f, -0.25f), new Vector3(1.2f, 0.1f, 0.25f), MatLib.Lit(Prim.Hex("202020"), 0.6f), false);
            Prim.Box("Red", car, new Vector3(-0.35f, 1.68f, -0.25f), new Vector3(0.45f, 0.1f, 0.22f), MatLib.Emissive(Prim.Hex("FF2020"), Prim.Hex("FF2020"), 4f), false);
            Prim.Box("Blue", car, new Vector3(0.35f, 1.68f, -0.25f), new Vector3(0.45f, 0.1f, 0.22f), MatLib.Emissive(Prim.Hex("2050FF"), Prim.Hex("2050FF"), 4f), false);
            Prim.PointLight(car, new Vector3(-0.4f, 2.0f, -0.25f), Prim.Hex("FF2020"), 0f, 14f).name = "RedLight";
            Prim.PointLight(car, new Vector3(0.4f, 2.0f, -0.25f), Prim.Hex("2050FF"), 0f, 14f).name = "BlueLight";
            foreach (var sx in new[] { -1f, 1f })
                UIFactory.WorldText(car, "POLICE", new Vector3(sx * 0.885f, 0.9f, 0.2f), new Vector3(0, sx * 90f, 0) + new Vector3(0, 180, 0), new Vector2(1.6f, 0.3f), 40, Prim.Hex("1E3C8C"));
            return car;
        }

        static IEnumerator Flash(Transform car)
        {
            Light red = null, blue = null;
            foreach (var l in car.GetComponentsInChildren<Light>()) { if (l.name == "RedLight") red = l; if (l.name == "BlueLight") blue = l; }
            for (int i = 0; car; i++)
            {
                bool a = (i / 2) % 2 == 0;
                if (red) red.intensity = a ? 6f : 0f;
                if (blue) blue.intensity = a ? 0f : 6f;
                yield return new WaitForSeconds(0.12f);
            }
        }

        /// <summary>Drive a prop along waypoints at a speed, turning smoothly, braking into the last one.</summary>
        static IEnumerator Drive(Transform car, Vector3[] pts, float speed)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = pts[i - 1], b = pts[i];
                float len = Vector3.Distance(a, b);
                for (float d = 0; d < len;)
                {
                    float v = i == pts.Length - 1 ? Mathf.Max(3f, speed * Mathf.Clamp01((len - d) / 14f)) : speed;
                    d = Mathf.Min(len, d + v * Time.deltaTime);
                    car.position = Vector3.Lerp(a, b, d / len);
                    var want = Quaternion.LookRotation(b - a);
                    car.rotation = Quaternion.RotateTowards(car.rotation, want, 140f * Time.deltaTime);
                    yield return null;
                }
            }
        }

        void Update()
        {
            if (runner.IsPlaying || ComputerUI.IsOpen || carry.Busy) return;
            // riddle 1 solved: the laptop leaves the desk for the backpack (on camera when he is still upstairs)
            if (Run.objectiveStep >= StepGoToLandmark && !LaptopPacked && !InputLock.PlayerLocked)
            {
                if (InFlat) StartCoroutine(PackLaptop());
                else apt.laptop.gameObject.SetActive(false);
                return;
            }
            if (InputLock.PlayerLocked) return;
            var kb = Keyboard.current;
            if (Run.objectiveStep >= StepSolveR1 && Time.frameCount > computerClosedFrame + 1 && kb != null && (kb.lKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame))
                OpenLaptop();
        }

        IEnumerator PackLaptop()
        {
            yield return carry.PackFromDesk(apt.laptop);
            GameEvents.Notify("LAPTOP PACKED", "Your laptop is in your backpack. Press [L] anywhere to take it out.");
        }

        void OpenLaptop()
        {
            int cur = CurrentRiddle();
            int focus = cur > 0 ? cur : -1;
            if (!LaptopPacked)
            {
                // still on the desk at home: use it there
                if (!InFlat) { GameEvents.Notify("LAPTOP", "Your laptop is on the desk in your flat."); return; }
                computer.Show(() => computerClosedFrame = Time.frameCount, focus);
                return;
            }
            if (investigation && investigation.Riding) { GameEvents.Notify("LAPTOP", "Stop and get off the bike first [E]."); return; }
            carry.Use(computer, focus, () => computerClosedFrame = Time.frameCount);
        }

        IEnumerator GoToStreet()
        {
            if (runner.IsPlaying) yield break;
            InputLock.Lock("travel", false);
            AudioManager.Instance.Play2D("door", 0.7f);
            yield return gm.Fader.FadeTo(1f, 0.5f);
            player.Teleport(city.apartmentEntrance, city.apartmentEntranceYaw);
            AudioManager.Instance.SetLoopLevel(rainLoop, 0.7f);
            if (!trafficLoop) trafficLoop = AudioManager.Instance.PlayLoop("traffic", 0.45f);
            yield return new WaitForSeconds(0.3f);
            InputLock.Unlock("travel");
            yield return gm.Fader.FadeTo(0f, 0.8f);
        }

        IEnumerator GoToApartment()
        {
            InputLock.Lock("travel", false);
            AudioManager.Instance.Play2D("door", 0.7f);
            yield return gm.Fader.FadeTo(1f, 0.5f);
            player.Teleport(apt.root.TransformPoint(new Vector3(1.7f, 0, -3.5f)), 0f);
            AudioManager.Instance.SetLoopLevel(rainLoop, 0.35f);
            if (trafficLoop) { AudioManager.Instance.StopLoop(trafficLoop); trafficLoop = null; }
            yield return new WaitForSeconds(0.3f);
            InputLock.Unlock("travel");
            yield return gm.Fader.FadeTo(0f, 0.8f);
        }

        // ================================================================== short in-game moments

        void EnterCine()
        {
            playerCam.enabled = false;
            cineCam.enabled = true;
            Atmosphere.CinematicDof(true);
            HUD.Instance?.SetVisible(false);
        }

        void ExitCine()
        {
            kit.StopAll();
            kit.LightsOff();
            cineCam.enabled = false;
            playerCam.enabled = true;
            Atmosphere.CinematicDof(false);
            HUD.Instance?.SetVisible(true);
            var anim = player.Rig.GetComponent<HumanoidAnimator>();
            anim.gesture = Gesture.None; anim.expression = Expression.Neutral; anim.lookTarget = null; anim.lookPoint = null;
        }

        void PlayPhotoMoment()
        {
            EnterCine();
            runner.Play(PhotoMoment(), () =>
            {
                ExitCine();
                if (Run.objectiveStep == StepPhoto) SetStep(StepLaptop);
                AudioManager.Instance.Play2D("notify", 0.5f, 0.9f);
            }, null);
        }

        IEnumerator PhotoMoment()
        {
            var anim = player.Rig.GetComponent<HumanoidAnimator>();
            Vector3 print = apt.photo.TransformPoint(new Vector3(0, 0.12f, 0));
            anim.lookPoint = print; anim.gesture = Gesture.TouchPhoto; anim.expression = Expression.Sad;
            kit.LightAt(print, print - apt.photo.forward * 0.5f);
            AudioManager.Instance.SetMusicLevel(0.45f);
            cineCam.Move(print - apt.photo.forward * 0.55f + Vector3.up * 0.1f, print, print - apt.photo.forward * 0.32f + Vector3.up * 0.03f, print, 6f, 34f, 30f);
            yield return new WaitForSeconds(2.2f);
            kit.Close(player.Rig, 0.85f, 35f, -0.05f, 30f);
            yield return DialoguePlayer.Say("GM_D01", player.Rig, true, true);
            yield return new WaitForSeconds(0.8f);
        }

        void PlayFirstMessage()
        {
            if (Run.objectiveStep < StepLaptop) SetStep(StepLaptop);
            EnterCine();
            runner.Play(FirstMessage(), () =>
            {
                ExitCine();
                SetStep(StepSolveR1);
                OpenLaptop();
            }, null);
        }

        IEnumerator FirstMessage()
        {
            var anim = player.Rig.GetComponent<HumanoidAnimator>();
            Vector3 screen = apt.laptop.TransformPoint(new Vector3(0, 0.14f, 0.1f));
            anim.lookPoint = screen; anim.expression = Expression.Tired;
            AudioManager.Instance.Play2D("notify", 0.6f, 0.7f);
            AudioManager.Instance.PlayMusic("music_suspense", 0.4f);
            // over the shoulder onto the glowing screen, then the face as the voice plays
            Vector3 eye = player.Rig.EyePoint;
            Vector3 dir = (screen - eye); dir.y = 0; dir.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, dir);
            cineCam.Move(eye - dir * 0.7f + right * 0.35f + Vector3.up * 0.1f, screen, eye - dir * 0.35f + right * 0.25f, screen, 7f, 40f, 34f);
            yield return new WaitForSeconds(1.2f);
            kit.Par(FaceShotLater(4.5f));
            yield return DialoguePlayer.SayFrom("GM_R01", laptopSpeaker);
            anim.expression = Expression.Determined;
            yield return new WaitForSeconds(0.8f);
        }

        IEnumerator FaceShotLater(float delay)
        {
            yield return new WaitForSeconds(delay);
            kit.PushIn(player.Rig, 1.0f, 0.7f, 160f, 9f, 30f, -0.04f);   // from the laptop's side
        }

        // ================================================================== OPENING CINEMATIC

        void PlayOpening()
        {
            EnterCine();
            var rig = player.Rig;
            var anim = rig.GetComponent<HumanoidAnimator>();
            player.GetComponent<CharacterController>().enabled = false;
            player.enabled = false;
            rig.transform.SetPositionAndRotation(apt.chairSeat.position, Quaternion.Euler(0, 0, 0));
            anim.sitting = true;
            officer = CineKit.Actor(CharacterCatalog.Officer(), world, apt.officerEntry.position, 0f);
            runner.Play(Opening(), EndOpening, null);
        }

        void EndOpening()
        {
            if (officer) Destroy(officer.gameObject);
            apt.door.SetOpen(false);
            var anim = player.Rig.GetComponent<HumanoidAnimator>();
            anim.sitting = false;
            player.enabled = true;
            player.GetComponent<CharacterController>().enabled = true;
            player.Teleport(apt.root.TransformPoint(new Vector3(1.0f, 0, 2.55f)), 0f);
            ExitCine();
            AudioManager.Instance.SetMusicLevel(0.35f);
            if (preview)
            {
                gm.LoadScene(SceneIds.MainMenu);
                return;
            }
            Run.openingSeen = true;
            if (Run.objectiveStep < StepPhoto) Run.objectiveStep = StepPhoto;
            gm.SaveRun();
            ResumeObjective();
            StartCoroutine(gm.Fader.FadeTo(0f, 1f));
        }

        Vector3 P(float x, float y, float z) => apt.root.TransformPoint(new Vector3(x, y, z));

        IEnumerator Opening()
        {
            var det = player.Rig;
            var dA = det.GetComponent<HumanoidAnimator>();
            var oA = officer.GetComponent<HumanoidAnimator>();
            var ui = CinematicUI.Instance;
            Vector3 print = apt.photo.TransformPoint(new Vector3(0, 0.12f, 0));
            dA.expression = Expression.Tired; dA.gesture = Gesture.None; dA.lookPoint = print;
            AudioManager.Instance.PlayMusic("music_grief", 0.55f);
            AudioManager.Instance.SetLoopLevel(rainLoop, 0.5f);

            // --- 1. Rain on the window. The city outside. Pan to a man alone at his desk.
            cineCam.Cut(P(2.9f, 1.75f, -1.4f), P(3.7f, 1.65f, 0.4f), 46f);
            StartCoroutine(gm.Fader.FadeTo(0f, 3f));
            kit.Par(ui.TitleCard("SADDAR, KARACHI", "11:47 PM", 3.2f, 1.6f, Fonts.UI));
            yield return new WaitForSeconds(4.2f);
            cineCam.Move(P(2.9f, 1.75f, -1.4f), P(3.7f, 1.65f, 0.4f), P(2.3f, 1.55f, 1.6f), det.EyePoint, 7f, 46f, 38f);
            yield return new WaitForSeconds(7.2f);

            // --- 2. The photograph. His finger on the glass.
            dA.gesture = Gesture.TouchPhoto; dA.expression = Expression.Grief; dA.shake = 0.15f;
            kit.LightAt(print, print - apt.photo.forward * 0.5f);
            cineCam.Move(print - apt.photo.forward * 0.6f + Vector3.up * 0.12f, print, print - apt.photo.forward * 0.34f + Vector3.up * 0.04f, print, 6.5f, 32f, 28f);
            yield return new WaitForSeconds(5.5f);
            kit.PushIn(det, 1.0f, 0.75f, 25f, 6f, 30f, -0.03f);
            yield return new WaitForSeconds(3.5f);

            // --- 3. A knock. He does not move.
            Vector3 doorPos = P(1.7f, 1.2f, -4.5f);
            AudioManager.Play3D("knock", doorPos, 0.9f, 2f, 20f);
            AudioManager.Instance.SetMusicLevel(0.2f);
            yield return new WaitForSeconds(1.2f);
            dA.lookPoint = null;
            kit.Close(det, 0.8f, -30f, 0.02f, 30f);
            yield return new WaitForSeconds(2.2f);
            AudioManager.Play3D("knock", doorPos, 1f, 2f, 20f);
            yield return new WaitForSeconds(1.8f);
            dA.gesture = Gesture.HeadDown; dA.shake = 0;

            // --- 4. The door opens. Sub-Inspector Bilal Qureshi, soaked, cap in the rain.
            cineCam.Cut(P(-2.9f, 2.2f, 3.6f), P(1.4f, 1.1f, -3.6f), 44f);
            apt.door.SetOpen(true, apt.officerEntry.position);
            yield return new WaitForSeconds(0.9f);
            kit.Par(CineKit.Walk(officer, 1.0f, P(1.7f, 0, -4.0f), P(0.6f, 0, -1.0f), apt.officerMark.position));
            cineCam.MoveTo(P(-2.4f, 1.9f, 3.2f), P(0.2f, 1.3f, 0.4f), 6f, 40f);
            yield return new WaitForSeconds(4.6f);
            oA.lookTarget = det.head;
            oA.expression = Expression.Sad;

            // OP_O01 - officer, seen past the detective's back
            yield return WaitUntilStopped(officer, 3f);
            CineKit.Face(officer, det.transform.position);
            kit.Close(officer, 1.5f, -18f, 0.05f, 34f);
            yield return DialoguePlayer.Say("OP_O01", officer);

            // OP_D01 - he answers without turning around
            kit.Close(det, 0.78f, 12f, 0.02f, 30f);
            yield return DialoguePlayer.Say("OP_D01", det, true, true);

            // OP_O02 - the news. Push in slowly.
            kit.PushIn(officer, 1.6f, 1.1f, -12f, 6f, 34f);
            yield return DialoguePlayer.Say("OP_O02", officer);
            dA.gesture = Gesture.None; dA.lookTarget = officer.head;
            kit.Close(det, 0.75f, 40f, 0f, 30f);
            dA.expression = Expression.Shocked;
            yield return new WaitForSeconds(1.4f);

            // OP_O03 - wide two-shot
            kit.TwoShot(det, officer, 3.4f, -1f, 42f);
            yield return DialoguePlayer.Say("OP_O03", officer);

            // OP_D02 - he stands, turns to face him
            dA.sitting = false;
            yield return new WaitForSeconds(0.6f);
            kit.Par(CineKit.Turn(det, officer.transform.position, 1.2f));
            yield return new WaitForSeconds(1.2f);
            kit.OTS(officer, det, 1f, 36f);
            yield return DialoguePlayer.Say("OP_D02", det);

            // OP_O04 / OP_O05 - the message, addressed to him
            kit.OTS(det, officer, -1f, 36f);
            yield return DialoguePlayer.Say("OP_O04", officer);
            kit.PushIn(officer, 1.1f, 0.8f, -15f, 4f, 32f);
            yield return DialoguePlayer.Say("OP_O05", officer);

            // OP_D03 - anger
            kit.Close(det, 0.85f, -20f, -0.08f, 32f);   // slightly low: he towers, then breaks
            cineCam.handheld = 0.6f;
            yield return DialoguePlayer.Say("OP_D03", det);
            cineCam.handheld = 0.35f;

            kit.Close(officer, 1.0f, 10f, 0f, 32f);
            yield return DialoguePlayer.Say("OP_O06", officer);

            // OP_D04 / OP_D05 - grief, then the wound underneath
            AudioManager.Instance.SetMusicLevel(0.35f);
            dA.lookTarget = null; dA.lookPoint = det.transform.position + det.transform.forward * 0.9f;   // eyes to the floor between them (the photo is behind him now)
            kit.PushIn(det, 1.0f, 0.75f, 20f, 7f, 32f, -0.4f);   // low, looking up into his bowed face
            yield return DialoguePlayer.Say("OP_D04", det);
            dA.lookPoint = null; dA.lookTarget = officer.head;
            kit.Close(det, 0.72f, -25f, 0f, 28f);
            yield return DialoguePlayer.Say("OP_D05", det);

            // OP_O07 / OP_O08 - the line that turns him
            kit.OTS(det, officer, 1f, 34f);
            yield return DialoguePlayer.Say("OP_O07", officer);
            AudioManager.Instance.SetMusicLevel(0.75f);
            kit.PushIn(officer, 1.3f, 0.65f, -8f, 9f, 32f);
            yield return DialoguePlayer.Say("OP_O08", officer);

            // --- 5. Silence. His face. Her photograph. Rain.
            dA.expression = Expression.Grief; dA.shake = 0.12f;
            kit.PushIn(det, 0.9f, 0.55f, 15f, 6f, 28f);
            yield return new WaitForSeconds(3.2f);
            dA.lookTarget = null; dA.lookPoint = print;
            kit.LightAt(print, print - apt.photo.forward * 0.5f);
            cineCam.Move(print - apt.photo.forward * 0.5f, print, print - apt.photo.forward * 0.25f, print, 5f, 30f, 24f);
            yield return new WaitForSeconds(3.4f);
            dA.expression = Expression.Determined; dA.shake = 0;
            kit.Close(det, 0.7f, 5f, 0f, 28f);
            yield return new WaitForSeconds(2.2f);

            // Bilal leaves him with it.
            oA.gesture = Gesture.HeadDown;
            kit.Par(CineKit.Walk(officer, 1.1f, P(0.6f, 0, -1.0f), P(1.7f, 0, -4.0f), apt.officerEntry.position));
            cineCam.Cut(P(3.0f, 2.3f, 3.8f), P(0.5f, 1.0f, 0.5f), 50f);
            cineCam.MoveTo(P(3.0f, 2.5f, 3.3f), P(0.5f, 0.9f, 0f), 6f, 54f);
            yield return new WaitForSeconds(4.5f);
            AudioManager.Instance.SetMusicLevel(0.9f);
            yield return gm.Fader.FadeTo(1f, 1.5f);
            AudioManager.Play3D("door", P(1.7f, 1.2f, -4.5f), 0.6f);
            yield return ui.TitleCard("THE RIDDLER", "EVERY WHY HAS A WHERE", 3.5f, 1.4f, Fonts.Title, true);
            yield return new WaitForSeconds(0.5f);
        }

        static IEnumerator WaitUntilStopped(HumanoidRig r, float max)
        {
            var a = r.GetComponent<HumanoidAnimator>();
            float t = 0;
            while (t < max && a.speed > 0.05f) { t += Time.deltaTime; yield return null; }
        }
    }
}
