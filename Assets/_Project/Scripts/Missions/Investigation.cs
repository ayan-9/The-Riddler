using System;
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
using UnityEngine.UI;

namespace Riddler.Missions
{
    /// <summary>
    /// The city investigation: a worker at every venue, the trail's destination (a beacon over the place,
    /// or the person waiting there), the handoff scene where the envelope with the next riddle changes hands,
    /// the detective's motorbike, and travel between Saddar and the other districts over Shahrah-e-Faisal.
    /// The detective carries his laptop in a shoulder bag the whole way.
    /// </summary>
    public class Investigation : MonoBehaviour
    {
        // ---- set up by the director
        PlayerController player; PlayerCamera playerCam; CineKit kit; CinematicRunner runner;
        CinematicCamera cam => kit.cam;
        Transform world; QualityTier quality;
        Action enterCine, exitCine;
        /// <summary>Riddle n's lead was followed: the envelope with riddle n + 1 is in the detective's hands.</summary>
        public Action<int> OnHandoff;

        readonly Dictionary<string, CityBlock> blocks = new Dictionary<string, CityBlock>();
        readonly Dictionary<string, HumanoidRig> workers = new Dictionary<string, HumanoidRig>();
        public string CurrentDistrict { get; private set; } = "saddar";

        public Lead Destination { get; private set; }
        HumanoidRig witness;
        GameObject beacon;

        public Bike Bike { get; private set; }
        public bool Riding { get; private set; }
        Transform playerParent;
        bool travelling;
        GameObject travelMenu;
        float objectiveTimer;
        public string TrailObjective { get; private set; }
        public static Investigation Instance { get; private set; }

        public void Init(Transform world, QualityTier q, CityBlock saddar, PlayerController player, PlayerCamera playerCam,
                         CineKit kit, CinematicRunner runner, Action enterCine, Action exitCine)
        {
            Instance = this;
            this.world = world; quality = q; this.player = player; this.playerCam = playerCam;
            this.kit = kit; this.runner = runner; this.enterCine = enterCine; this.exitCine = exitCine;
            playerParent = player.transform.parent;
            blocks["saddar"] = saddar;
            SpawnWorkers("saddar");

            // the detective's motorbike, parked on the road outside Mehran Heights
            var e = saddar.apartmentEntrance;
            Bike = Bike.Build(world, new Vector3(e.x + 3f, 0, -RoadEdge), 90f);
            Bike.roadZ = 0; Bike.maxX = 104f; Bike.EngineOff();
            var grab = Prim.Box("RideTrigger", Bike.transform, new Vector3(0, 0.8f, 0), new Vector3(1.4f, 1.6f, 2.4f), null);
            grab.GetComponent<Collider>().isTrigger = true; grab.GetComponent<Renderer>().enabled = false;
            Interactable.Add(grab, "Ride your motorbike", _ => Mount());
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        const float RoadEdge = 5.2f;

        // ================================================================== districts

        CityBlock Block(string id)
        {
            if (blocks.TryGetValue(id, out var b)) return b;
            b = CityBuilder.Build(world, quality, CaseRoute.DistrictById(id));
            blocks[id] = b;
            SpawnWorkers(id);
            b.root.gameObject.SetActive(id == CurrentDistrict);   // built ahead of the trip, shown on arrival
            return b;
        }

        /// <summary>A district's block, built if needed and shown (cut-scenes set elsewhere: Bilal's run to Universal Heights).</summary>
        public CityBlock ShowDistrict(string id)
        {
            var b = Block(id);
            b.root.gameObject.SetActive(true);
            return b;
        }

        float RoadZ(string districtId) => CityBuilder.OriginOf(districtId == "saddar" ? null : CaseRoute.DistrictById(districtId)).z;

        /// <summary>Where the worker at a venue stands, and which way the street is.</summary>
        bool VenueSpot(Venue v, out Vector3 pos, out float faceYaw)
        {
            pos = default; faceYaw = 0;
            var b = Block(v.district);
            Transform spot = null;
            if (v.landmark) b.landmarks.TryGetValue(v.id, out spot);
            else b.venues.TryGetValue(v.id, out spot);
            if (!spot) return false;
            pos = spot.position; pos.y = Mathf.Max(0.16f, pos.y);
            float roadZ = RoadZ(v.district);
            faceYaw = pos.z > roadZ ? 180f : 0f;   // face the street
            return true;
        }

        void SpawnWorkers(string districtId)
        {
            foreach (var v in CaseRoute.Venues.Where(x => x.district == districtId))
            {
                if (!VenueSpot(v, out var pos, out var yaw)) { Debug.LogWarning($"[Investigation] No spot for venue {v.id}"); continue; }
                var rig = HumanoidRig.Build(Look(v.id, v.female), blocks[districtId].root, Vector3.zero, 0);
                rig.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
                rig.gameObject.name = $"{v.workerName} ({v.workerRole}, {v.name})";
                rig.gameObject.AddComponent<HumanoidAnimator>();
                var col = Prim.Box("TalkTrigger", rig.transform, new Vector3(0, 1f, 0), new Vector3(0.9f, 2f, 0.9f), null);
                col.GetComponent<Collider>().isTrigger = true; col.GetComponent<Renderer>().enabled = false;
                var venue = v;
                Interactable.Add(col, $"Talk to {v.workerName} ({v.workerRole})", _ => TalkToWorker(venue));
                workers[v.id] = rig;
            }
        }

        static HumanoidLook Look(string key, bool female)
        {
            var r = new System.Random(key.GetHashCode() & 0x7fffffff);
            for (int i = 0; i < 40; i++) { var l = CharacterCatalog.Pedestrian(r); if (l.female == female) return l; }
            return CharacterCatalog.Pedestrian(r);
        }

        /// <summary>The detective's shoulder bag with his laptop: worn for the whole investigation.</summary>
        static void LaptopBag(HumanoidRig rig)
        {
            if (!rig || !rig.chest) return;
            var leather = MatLib.Lit(Prim.Hex("3A2A1C"), 0.35f);
            var bag = Prim.Group("LaptopBag", rig.transform, new Vector3(-0.24f, 0.92f, -0.02f));
            Prim.Box("Bag", bag, Vector3.zero, new Vector3(0.08f, 0.3f, 0.4f), leather, false);
            Prim.Box("Flap", bag, new Vector3(-0.045f, 0.08f, 0), new Vector3(0.02f, 0.16f, 0.41f), MatLib.Lit(Prim.Hex("2A1E14"), 0.35f), false);
            Prim.Box("Buckle", bag, new Vector3(-0.058f, 0.02f, 0), new Vector3(0.01f, 0.04f, 0.05f), MatLib.Lit(Prim.Hex("C8A040"), 0.8f, 0.9f), false);
            // strap across the chest, riding with the torso
            var strap = Prim.Box("Strap", rig.chest, new Vector3(0, 0.02f, 0.12f), new Vector3(0.05f, 0.62f, 0.02f), leather, false, new Vector3(0, 0, 38f));
            strap.transform.localPosition = new Vector3(0, -0.02f, 0.135f);
            var back = Prim.Box("StrapBack", rig.chest, new Vector3(0, -0.02f, -0.135f), new Vector3(0.05f, 0.62f, 0.02f), leather, false, new Vector3(0, 0, 38f));
        }

        // ================================================================== the trail

        /// <summary>Point the investigation at a lead (null clears it).</summary>
        public void SetDestination(Lead lead)
        {
            Destination = lead;
            if (beacon) Destroy(beacon);
            if (witness) Destroy(witness.gameObject);
            if (victim && (lead == null || lead.delivery != Delivery.Body || victimFor != lead)) { Destroy(victim.gameObject); victim = null; victimFor = null; }
            if (lead == null) { TrailObjective = null; return; }
            var block = Block(lead.venue.district);
            if (!VenueSpot(lead.venue, out var pos, out var yaw)) return;
            // a green column of light over the place: visible from down the street
            beacon = new GameObject("TrailBeacon");
            beacon.transform.SetParent(block.root, true);
            beacon.transform.position = pos + Vector3.up * 0.05f;
            Prim.Cyl("Column", beacon.transform, new Vector3(0, 14f, 0), 0.16f, 28f, MatLib.Emissive(Prim.Hex("0E3A1A"), Prim.Hex("3FD06A"), 2.2f), false);
            Prim.Cyl("Ring", beacon.transform, new Vector3(0, 0.02f, 0), 2.2f, 0.02f, MatLib.Emissive(Prim.Hex("0E3A1A"), Prim.Hex("3FD06A"), 1.2f), false);
            UIFactory.WorldText(beacon.transform, "?", new Vector3(0, 4.2f, 0), Vector3.zero, new Vector2(1.6f, 1.6f), 220, new Color(0.3f, 0.95f, 0.45f, 0.9f), Fonts.Title).GetComponentInParent<Canvas>(true).gameObject.AddComponent<Billboard>();
            Prim.PointLight(beacon.transform, new Vector3(0, 2.5f, 0), Prim.Hex("3FD06A"), 2f, 7f);

            PlaceDrop(lead, pos, yaw);

            if (lead.kind == LeadKind.Person && !IsRiddler(lead))
            {
                // the witness waits beside the worker
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                witness = HumanoidRig.Build(PersonLook(lead.person), block.root, Vector3.zero, 0);
                witness.transform.SetPositionAndRotation(pos + side * 1.3f, Quaternion.Euler(0, yaw, 0));
                witness.gameObject.name = lead.person.name;
                witness.gameObject.AddComponent<HumanoidAnimator>();
                var col = Prim.Box("TalkTrigger", witness.transform, new Vector3(0, 1f, 0), new Vector3(0.9f, 2f, 0.9f), null);
                col.GetComponent<Collider>().isTrigger = true; col.GetComponent<Renderer>().enabled = false;
                Interactable.Add(col, $"Talk to {lead.person.name}", _ => StartHandoff(witness, lead.person.name, true));
                beacon.transform.position = witness.transform.position;
            }
            RefreshObjective();
        }

        /// <summary>Riddle 19 names the Riddler himself: he is not waiting there. The worker downstairs is.</summary>
        static bool IsRiddler(Lead l) => l.riddle == CaseRoute.LastLead;

        static HumanoidLook PersonLook(Person p)
        {
            var l = Look("person_" + p.name, p.female);
            l.name = p.name;
            return l;
        }

        void TalkToWorker(Venue v)
        {
            if (runner.IsPlaying || !workers.TryGetValue(v.id, out var w)) return;
            if (Destination != null && Destination.venue == v)
            {
                if (Destination.kind == LeadKind.Place || IsRiddler(Destination)) { StartHandoff(w, v.workerName, false); return; }
                StartCoroutine(DialoguePlayer.SayText(v.workerName.ToUpperInvariant(), SeededVoice.PointsAt(Destination.person), w, Expression.Neutral, SeededVoice.WorkerVoice(v)));
                return;
            }
            var chatter = SeededVoice.Chatter(v);
            StartCoroutine(DialoguePlayer.SayText(v.workerName.ToUpperInvariant(), chatter[Mathf.Abs((v.id + Time.frameCount / 600).GetHashCode()) % chatter.Length], w, Expression.Neutral, SeededVoice.WorkerVoice(v)));
        }

        void StartHandoff(HumanoidRig giver, string giverName, bool isWitness)
        {
            if (runner.IsPlaying || Destination == null) return;
            if (Riding) Dismount();
            var lead = Destination;
            runner.Play(Handoff(giver, giverName, isWitness, lead), () => FinishHandoff(lead), null);
        }

        GameObject envelope;

        // ---- the riddle's drop at the destination: a painted wall (kept), a body in the street, the room upstairs
        readonly Dictionary<string, Transform> walls = new Dictionary<string, Transform>();
        HumanoidRig victim; Lead victimFor; Transform victimLetter;
        RiddleDrops.Room room; Bounds roomBounds; bool inRoom; Vector3 returnPos; float returnYaw;

        /// <summary>The riddle the lead hands over, in the words the laptop shows for it.</summary>
        static string RiddleText(Lead lead)
        {
            var p = PuzzleFor(lead.riddle + 1);
            return p != null ? p.riddle.Trim() : "";
        }

        Transform VenueTransform(Venue v)
        {
            var b = Block(v.district);
            Transform spot = null;
            if (v.landmark) b.landmarks.TryGetValue(v.id, out spot); else b.venues.TryGetValue(v.id, out spot);
            return spot;
        }

        void PlaceDrop(Lead lead, Vector3 pos, float yaw)
        {
            var spot = VenueTransform(lead.venue);
            if (!spot) return;
            if (lead.delivery == Delivery.Wall && !walls.ContainsKey(lead.venue.id))
            {
                // a shop: across the facade above the shutter. A landmark: a free-standing hoarding beside the spot.
                Transform host = spot.parent;
                if (lead.venue.landmark || !host || !host.Find("PillarL"))
                {
                    var street = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                    host = Prim.Group("RiddleHoarding", Block(lead.venue.district).root);
                    host.position = pos - street * 1.2f + Quaternion.Euler(0, yaw, 0) * Vector3.right * 3.2f + Vector3.down * 2.2f;
                    host.rotation = Quaternion.LookRotation(-street);
                    Prim.Box("Board", host, new Vector3(0, 4.55f, 0.08f), new Vector3(6.2f, 3.0f, 0.12f), MatLib.Lit(Prim.Hex("2C2A28"), 0.2f));
                    foreach (var lx in new[] { -2.6f, 2.6f }) Prim.Box("Leg", host, new Vector3(lx, 2.65f, 0.08f), new Vector3(0.15f, 0.95f, 0.15f), MatLib.Lit(Prim.Hex("4A4E52"), 0.5f, 0.6f));
                    Prim.Group("PillarL", host, new Vector3(-3.4f, 0, 0));   // tells Graffiti how wide the board is
                }
                walls[lead.venue.id] = RiddleDrops.Graffiti(host, RiddleText(lead));
            }
            if (lead.delivery == Delivery.Body && !victim)
            {
                var street = Quaternion.Euler(0, yaw, 0) * Vector3.forward;   // the worker faces the street
                var side = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                victim = RiddleDrops.Body(Block(lead.venue.district).root, pos + street * 1.5f - side * 2.6f, side, RiddleText(lead), this, out victimLetter);
                victimFor = lead;
            }
        }

        IEnumerator Handoff(HumanoidRig giver, string giverName, bool isWitness, Lead lead)
        {
            enterCine();
            if (beacon) beacon.SetActive(false);   // no light column through the middle of the scene
            var det = player.Rig;
            var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            // stand the detective in front of the giver, facing them
            Vector3 front = giver.transform.position + giver.transform.forward * 1.5f;
            player.Teleport(front, CineKit.YawTo(player.transform, giver.transform.position));
            CineKit.Face(det, giver.transform.position);
            CineKit.Face(giver, det.transform.position);
            gA.lookTarget = det.head; dA.lookTarget = giver.head;
            bool female = isWitness ? lead.person.female : lead.venue.female;
            string name = giverName.ToUpperInvariant();
            string riddle = RiddleText(lead);

            if (isWitness) { yield return WitnessScene(giver, name, female, lead, riddle); yield break; }
            switch (lead.delivery)
            {
                case Delivery.Wall: yield return WallScene(giver, name, female, lead); break;
                case Delivery.Body: yield return BodyScene(giver, name, female, lead); break;
                case Delivery.Building: yield return BuildingScene(giver, name, female, lead, riddle); break;
                default: yield return EnvelopeScene(giver, name, female, lead, riddle); break;
            }
        }

        /// <summary>The envelope, with the riddle written across it, in the giver's right hand.</summary>
        void GiveEnvelope(HumanoidRig giver, string riddle)
        {
            envelope = RiddleDrops.Letter(null, riddle, true).gameObject;
            if (giver.rHand) CineKit.Attach(envelope.transform, giver.rHand, new Vector3(0, -0.08f, 0.04f), new Vector3(90, 0, 90));
        }

        IEnumerator HandOver(HumanoidRig giver, HumanoidAnimator gA, HumanoidAnimator dA)
        {
            var det = player.Rig;
            kit.TwoShot(det, giver, 2.2f, 1f, 34f, -0.3f);
            gA.gesture = Gesture.Reach; dA.gesture = Gesture.Reach;
            yield return new WaitForSeconds(0.9f);
            AudioManager.Play3D("bag", det.transform.position, 0.6f);
            if (det.rHand) CineKit.Attach(envelope.transform, det.rHand, new Vector3(0, -0.08f, 0.04f), new Vector3(90, 0, 90));
            gA.gesture = Gesture.None;
            yield return new WaitForSeconds(0.6f);
            dA.gesture = Gesture.HoldUp;
        }

        IEnumerator WitnessScene(HumanoidRig giver, string name, bool female, Lead lead, string riddle)
        {
            var det = player.Rig; var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            GiveEnvelope(giver, riddle);
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            yield return DialoguePlayer.SayAs(female ? "VN_P03" : "VN_P01", giver, name);
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("VN_D04", det);
            kit.Close(giver, 0.95f, -20f, 0f, 32f);
            var reg = PuzzleFor(lead.riddle + 1);
            yield return DialoguePlayer.SayText(name, SeededVoice.WitnessGist(reg != null ? FirstLine(reg) : null), giver, Expression.Neutral, SeededVoice.WitnessVoice(lead.person));
            yield return DialoguePlayer.SayAs(female ? "VN_P04" : "VN_P02", giver, name);
            yield return HandOver(giver, gA, dA);
            kit.Close(det, 0.85f, 25f, 0f, 30f);
            yield return DialoguePlayer.Say("VN_D03", det);
            yield return Read(envelope.transform, riddle);
        }

        IEnumerator EnvelopeScene(HumanoidRig giver, string name, bool female, Lead lead, string riddle)
        {
            var det = player.Rig; var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            GiveEnvelope(giver, riddle);
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            int v = lead.riddle % 2;
            yield return DialoguePlayer.SayAs(female ? "VN_F01" : v == 0 ? "VN_W01" : "VN_W03", giver, name);
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("VN_D01", det);
            kit.Close(giver, 0.95f, -20f, 0f, 32f);
            yield return DialoguePlayer.SayAs(female ? "VN_F03" : "VN_W04", giver, name);
            kit.TwoShot(det, giver, 2.6f, -1f, 38f);
            gA.gesture = Gesture.HoldUp;
            yield return DialoguePlayer.SayAs(female ? "VN_F02" : "VN_W02", giver, name);
            yield return HandOver(giver, gA, dA);
            kit.Close(det, 0.85f, 25f, 0f, 30f);
            yield return DialoguePlayer.Say("VN_D03", det);
            yield return Read(envelope.transform, riddle);
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("VN_D02", det);
        }

        IEnumerator WallScene(HumanoidRig giver, string name, bool female, Lead lead)
        {
            var det = player.Rig; var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            if (!walls.TryGetValue(lead.venue.id, out var wall) || !wall) { PlaceDrop(lead, giver.transform.position, giver.transform.eulerAngles.y); walls.TryGetValue(lead.venue.id, out wall); }
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            gA.gesture = Gesture.Point; gA.lookTarget = null; gA.lookPoint = wall ? wall.position : (Vector3?)null;
            yield return DialoguePlayer.SayAs(female ? "VN_FW01" : "VN_WW01", giver, name);
            if (wall)
            {
                // both turn to the wall; the camera finds it from the street
                Vector3 c = wall.position, outV = -wall.forward;
                dA.lookTarget = null; dA.lookPoint = c;
                kit.Par(CineKit.Turn(det, c, 0.8f));
                cam.Move(c + outV * 8.5f + Vector3.down * 2.6f - wall.right * 2.2f, c, c + outV * 6.2f + Vector3.down * 2.1f - wall.right * 0.8f, c, 4.5f, 52f, 46f);
                yield return new WaitForSeconds(3.2f);
                kit.Close(det, 0.9f, 25f, 0.05f, 32f);
                yield return DialoguePlayer.Say("VN_D05", det);
                // he photographs it: the flash, then the words, straight on
                dA.gesture = Gesture.HoldUp;
                yield return new WaitForSeconds(0.5f);
                AudioManager.Play3D("click", det.transform.position, 0.8f);
                var flash = Prim.PointLight(null, det.EyePoint + det.transform.forward * 0.4f, Color.white, 30f, 12f);
                yield return new WaitForSeconds(0.08f);
                if (flash) Destroy(flash.gameObject);
                cam.Move(c + outV * 7.6f + Vector3.down * 0.6f, c, c + outV * 6.8f + Vector3.down * 0.5f, c, ReadTime(RiddleText(lead)), 48f, 46f);
                yield return new WaitForSeconds(ReadTime(RiddleText(lead)));
            }
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("VN_D02", det);
        }

        IEnumerator BodyScene(HumanoidRig giver, string name, bool female, Lead lead)
        {
            var det = player.Rig; var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            if (!victim) PlaceDrop(lead, giver.transform.position, giver.transform.eulerAngles.y);
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            gA.gesture = Gesture.Point; gA.expression = Expression.Shocked; gA.lookTarget = null; gA.lookPoint = victim ? victim.head.position : (Vector3?)null;
            yield return DialoguePlayer.SayAs(female ? "VN_FB01" : "VN_WB01", giver, name);
            if (!victim) yield break;
            Vector3 vc = victim.chest ? victim.chest.position : victim.transform.position;
            // the man on the pavement, from the detective's side
            // from the side away from the detective, high, so nobody stands in the way
            Vector3 across = victim.transform.up; across = Vector3.Cross(Vector3.up, across).normalized;   // perpendicular to his length
            if (Vector3.Dot(across, det.transform.position - vc) > 0) across = -across;
            cam.Move(vc + across * 3.4f + Vector3.up * 2.4f, vc, vc + across * 2.5f + Vector3.up * 1.6f, vc, 4f, 46f, 42f);
            dA.lookTarget = null; dA.lookPoint = vc;
            yield return new WaitForSeconds(2.6f);
            kit.Close(det, 0.9f, -20f, 0f, 32f);
            dA.expression = Expression.Grief;
            yield return DialoguePlayer.Say("VN_D06", det);
            gA.gesture = Gesture.None;
            // he kneels beside him and takes the letter from his hand
            Vector3 hand = victimLetter ? victimLetter.position : vc;
            Vector3 kneel = hand + (det.transform.position - hand).normalized * 0.75f; kneel.y = det.transform.position.y;
            player.Teleport(kneel, CineKit.YawTo(player.transform, hand));
            CineKit.Face(det, hand);
            dA.crouch = true; dA.lookPoint = hand; dA.gesture = Gesture.Reach;
            cam.Cut(hand + (kneel - hand).normalized * 1.6f + Vector3.up * 1.0f + det.transform.right * 0.9f, hand, 40f);
            yield return new WaitForSeconds(1.4f);
            if (victimLetter && det.rHand)
            {
                AudioManager.Play3D("bag", hand, 0.5f, 1f, 10f, 1.3f);
                CineKit.Attach(victimLetter, det.rHand, new Vector3(0, -0.12f, 0.04f), new Vector3(90, 0, 90));
            }
            dA.gesture = Gesture.HoldUp;
            yield return new WaitForSeconds(0.5f);
            dA.expression = Expression.Rage;
            kit.Close(det, 0.85f, 20f, -0.2f, 32f);
            yield return DialoguePlayer.Say("VN_D07", det);
            if (victimLetter) yield return Read(victimLetter, RiddleText(lead));
            dA.crouch = false;
        }

        IEnumerator BuildingScene(HumanoidRig giver, string name, bool female, Lead lead, string riddle)
        {
            var det = player.Rig; var gA = CineKit.Anim(giver); var dA = CineKit.Anim(det);
            var gm = GameManager.Instance;
            bool rehan = IsRiddler(lead);
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            if (rehan)
            {
                yield return DialoguePlayer.SayAs(female ? "VN_FR01" : "VN_WR01", giver, name);
                kit.Close(giver, 0.95f, -20f, 0f, 32f);
                yield return DialoguePlayer.SayAs(female ? "VN_FR02" : "VN_WR02", giver, name);
            }
            else yield return DialoguePlayer.SayAs(female ? "VN_FI01" : "VN_WI01", giver, name);
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("VN_D08", det);

            // upstairs: a room built out of sight high above the street (below y = -30 counts as falling out of the world), entered under a fade
            yield return gm.Fader.FadeTo(1f, 0.6f);
            AudioManager.Play3D("door", det.transform.position, 0.6f);
            returnPos = player.transform.position; returnYaw = player.transform.eulerAngles.y;
            var origin = Block(lead.venue.district).root.position + new Vector3(0, 150f, 0);
            room = RiddleDrops.Storeroom(world, origin, riddle, rehan);
            roomBounds = new Bounds(origin + Vector3.up * 1.5f, new Vector3(6, 4, 6));
            RainFX.Indoors.Add(roomBounds);
            inRoom = true;
            Vector3 stand = origin + new Vector3(-1.05f, 0.02f, 0.75f);   // off to the left: the camera reads the wall past him
            player.Teleport(stand, 0f);
            CineKit.Face(det, origin + new Vector3(0, 0, 3));
            dA.lookTarget = null; dA.lookPoint = room.wallText.position;
            Vector3 w = room.wallText.position;
            cam.Move(origin + new Vector3(-1.9f, 1.75f, -2.1f), w, origin + new Vector3(-1.5f, 1.65f, -1.6f), w, 4f, 56f, 50f);
            yield return new WaitForSeconds(0.2f);
            StartCoroutine(gm.Fader.FadeTo(0f, 0.8f));
            yield return new WaitForSeconds(1.6f);
            kit.Close(det, 0.85f, -25f, 0f, 34f);
            yield return DialoguePlayer.Say("VN_D09", det);
            // the words on the wall
            Vector3 wc = w + Vector3.right * 0.3f;
            cam.Move(wc + new Vector3(0.35f, -0.1f, -2.6f), wc, wc + new Vector3(0.3f, -0.05f, -2.3f), wc, ReadTime(riddle), 50f, 48f);
            yield return new WaitForSeconds(Mathf.Min(4f, ReadTime(riddle)));
            // and the same words in the letter on the table
            dA.lookPoint = room.letter.position; dA.gesture = Gesture.Reach;
            yield return new WaitForSeconds(0.9f);
            if (det.rHand) CineKit.Attach(room.letter, det.rHand, new Vector3(0, -0.12f, 0.04f), new Vector3(90, 0, 90));
            AudioManager.Play3D("bag", det.transform.position, 0.5f, 1f, 10f, 1.3f);
            dA.gesture = Gesture.HoldUp;
            yield return Read(room.letter, riddle, 3.5f);
            yield return gm.Fader.FadeTo(1f, 0.5f);
            LeaveRoom();
            yield return new WaitForSeconds(0.2f);
            kit.TwoShot(det, giver, 3.0f, 1f, 40f);
            StartCoroutine(gm.Fader.FadeTo(0f, 0.6f));
            yield return DialoguePlayer.Say("VN_D02", det);
        }

        void LeaveRoom()
        {
            if (!inRoom) return;
            inRoom = false;
            RainFX.Indoors.Remove(roomBounds);
            if (room != null && room.root) Destroy(room.root.gameObject);
            room = null;
            player.Teleport(returnPos, returnYaw);
        }

        static float ReadTime(string text) => Mathf.Clamp(2.5f + (text ?? "").Length * 0.03f, 4f, 9f);

        /// <summary>
        /// Over his shoulder, close: the riddle as he reads it. The paper is held in front of his eyes for the
        /// shot (its writing towards the camera), then goes back to his hand.
        /// </summary>
        IEnumerator Read(Transform paper, string riddle, float minTime = 0f)
        {
            if (!paper) yield break;
            var det = player.Rig;
            Transform oldParent = paper.parent; Vector3 lp = paper.localPosition; Quaternion lr = paper.localRotation;
            Vector3 fwd = det.transform.forward;
            Vector3 eye = det.EyePoint + fwd * 0.14f;
            Vector3 dir = (fwd + Vector3.down * 0.55f).normalized;
            paper.SetParent(null, true);
            var sheet = paper.Find("Paper");
            float h = sheet ? sheet.localScale.y : 0.18f;
            float dist = Mathf.Max(0.46f, h * 1.3f / (2f * Mathf.Tan(16f * Mathf.Deg2Rad)));
            paper.position = eye + dir * dist;
            paper.rotation = Quaternion.LookRotation(dir, Vector3.Cross(dir, det.transform.right));
            float t = Mathf.Max(minTime, ReadTime(riddle));
            cam.Move(eye - dir * 0.04f, paper.position, eye + dir * 0.04f, paper.position, t, 34f, 32f);
            yield return new WaitForSeconds(t);
            if (paper && oldParent) { paper.SetParent(oldParent, false); paper.localPosition = lp; paper.localRotation = lr; }
        }

        static string FirstLine(PuzzleInstance p)
        {
            var d = p.Doc(p.registerDoc);
            if (d == null) return "";
            var lines = d.content.Split('\n');
            return lines.Length > 2 ? lines[2].Trim().Trim('"') : lines[0];
        }

        static PuzzleInstance PuzzleFor(int n) => n >= 1 && n <= 20 ? GameManager.Instance.Puzzles.Get(n) : null;

        void FinishHandoff(Lead lead)
        {
            kit.StopAll();
            if (envelope) Destroy(envelope);
            LeaveRoom();
            GameManager.Instance.Fader.Set(0f);
            if (victim && victimFor == lead) { Destroy(victim.gameObject); victim = null; victimFor = null; }   // the ambulance has taken him
            if (player.Rig) CineKit.Anim(player.Rig).crouch = false;
            foreach (var r in new[] { player.Rig, witness })
                if (r) { var a = CineKit.Anim(r); a.gesture = Gesture.None; a.lookTarget = null; }
            foreach (var w in workers.Values) if (w) { var a = CineKit.Anim(w); a.gesture = Gesture.None; a.lookTarget = null; }
            exitCine();
            SetDestination(null);
            OnHandoff?.Invoke(lead.riddle);
        }

        // ================================================================== objective

        public void RefreshObjective()
        {
            if (Destination == null) { TrailObjective = null; return; }
            var l = Destination; var d = CaseRoute.DistrictById(l.venue.district);
            string who = IsRiddler(l) ? $"Rehan Siddiqui rented a room above {l.venue.name}. Go there and ask {l.venue.workerRole}"
                : l.kind == LeadKind.Person ? $"Find {l.person.name} ({l.person.job}) at {l.venue.name}" : $"Go to {l.venue.name} and ask {l.venue.workerRole}";
            string where;
            if (player.transform.position.z < -100f && !Riding)
                where = "Leave the flat first: out of the front door, then down the stairs under the green EXIT sign.";
            else if (l.venue.district != CurrentDistrict)
                where = $"It is in {d.name}: ride your bike east to the Shahrah-e-Faisal sign at the end of the road.";
            else if (VenueSpot(l.venue, out var pos, out _))
            {
                Vector3 from = Riding ? Bike.transform.position : player.transform.position;
                float dist = Vector3.Distance(new Vector3(from.x, 0, from.z), new Vector3(pos.x, 0, pos.z));
                string dir = pos.x > from.x + 4 ? "east" : pos.x < from.x - 4 ? "west" : "here";
                string sideTxt = pos.z > RoadZ(l.venue.district) ? "north side" : "south side";
                where = dist < 6 ? "Right here. Talk to them [E]." : $"{dist:0} m {dir}, {sideTxt} of {d.road} - follow the green light.";
            }
            else where = "";
            string bikeHint = Riding ? (Mathf.Abs(Bike.speed) < 3f ? "   [E] Get off the bike" : "") : (Bike && Vector3.Distance(Bike.transform.position, player.transform.position) > 25f ? "   [B] Call your bike" : "");
            TrailObjective = $"{who}. {where}{bikeHint}";
            GameEvents.RaiseObjective(TrailObjective);
        }

        // ================================================================== the bike

        public void Mount()
        {
            if (Riding || runner.IsPlaying || travelling) return;
            Riding = true;
            player.enabled = false;
            player.GetComponent<CharacterController>().enabled = false;
            var inter = player.GetComponent<PlayerInteractor>(); if (inter) inter.enabled = false;
            HUD.Instance?.SetPrompt(null);
            player.transform.SetParent(Bike.seat, false);
            player.transform.localPosition = new Vector3(0, -0.48f, -0.08f);
            player.transform.localRotation = Quaternion.identity;
            var a = CineKit.Anim(player.Rig); a.sitting = true; a.gesture = Gesture.Ride; a.speed = 0;
            playerCam.enabled = false;
            Bike.cam = playerCam.GetComponent<Camera>();
            Bike.cameraActive = true; Bike.controllable = true;
            Bike.EngineOn();
            AudioManager.Play3D("door", Bike.transform.position, 0.3f, 2f, 20f, 1.6f);
        }

        public void Dismount()
        {
            if (!Riding) return;
            Riding = false;
            Bike.controllable = false; Bike.cameraActive = false; Bike.speed = 0; Bike.EngineOff();
            player.transform.SetParent(playerParent, true);
            var a = CineKit.Anim(player.Rig); a.sitting = false; a.gesture = Gesture.None;
            var side = Bike.transform.position - Bike.transform.right * 0.9f; side.y = 0.05f;
            player.GetComponent<CharacterController>().enabled = true;
            player.enabled = true;
            var inter = player.GetComponent<PlayerInteractor>(); if (inter) inter.enabled = true;
            player.Teleport(side, Bike.transform.eulerAngles.y);
            playerCam.enabled = true;
        }

        /// <summary>[B]: the bike is brought round to the kerb beside the detective.</summary>
        void CallBike()
        {
            if (Riding || travelling) return;
            var p = player.transform.position;
            float roadZ = RoadZ(CurrentDistrict);
            float edge = p.z > roadZ ? RoadEdge : -RoadEdge;
            Bike.transform.SetPositionAndRotation(new Vector3(Mathf.Clamp(p.x + 1.5f, Bike.minX + 2, Bike.maxX - 2), 0, roadZ + edge), Quaternion.Euler(0, 90, 0));
            Bike.roadZ = roadZ;
            SetBikeYaw(90f);
            AudioManager.Instance.Play2D("notify", 0.4f, 1.2f);
            GameEvents.Notify("BIKE", "Your motorbike is at the kerb.");
        }

        void SetBikeYaw(float yaw) => Bike.SetHeading(yaw);

        // ================================================================== travel

        void OpenTravelMenu()
        {
            if (travelMenu || travelling) return;
            Bike.controllable = false; Bike.speed = 0;
            InputLock.Lock("travelmenu", true);
            var c = UIFactory.Canvas("[Travel]", 600);
            travelMenu = c.gameObject;
            var panel = UIFactory.Panel(c.transform, "Panel", new Color(0.03f, 0.04f, 0.05f, 0.94f));
            ((RectTransform)panel.transform).Box(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 560));
            var title = UIFactory.Label(panel.transform, "SHAHRAH-E-FAISAL\n<size=20><color=#8B8A86>Where to, Arsalan?</color></size>", 40, UIFactory.OffWhite, Fonts.Title, TextAnchor.MiddleCenter);
            ((RectTransform)title.transform).Box(new Vector2(0.5f, 1), new Vector2(0, -70), new Vector2(700, 110));
            title.supportRichText = true;
            float y = -170;
            foreach (var d in CaseRoute.Districts)
            {
                var dd = d;
                bool here = d.id == CurrentDistrict;
                bool trail = Destination != null && Destination.venue.district == d.id;
                string label = d.name.ToUpperInvariant() + (here ? "   <color=#8B8A86>(you are here)</color>" : "") + (trail ? "   <color=#4FBF6A>< THE TRAIL LEADS HERE</color>" : "");
                var b = UIFactory.Button(panel.transform, label, () => { CloseTravelMenu(); if (!here) StartCoroutine(TravelTo(dd.id)); }, 22,
                    trail ? new Color(0.1f, 0.3f, 0.16f, 0.6f) : new Color(1, 1, 1, 0.05f));
                b.GetComponentInChildren<Text>().supportRichText = true;
                b.interactable = !here;
                ((RectTransform)b.transform).Box(new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(640, 56));
                y -= 66;
            }
            var cancel = UIFactory.Button(panel.transform, "STAY HERE", () => { CloseTravelMenu(); Bike.transform.position += Vector3.left * 6f; }, 20, UIFactory.MutedRed);
            ((RectTransform)cancel.transform).Box(new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(300, 50));
        }

        void CloseTravelMenu()
        {
            if (travelMenu) Destroy(travelMenu);
            travelMenu = null;
            InputLock.Unlock("travelmenu");
            if (Riding) Bike.controllable = true;
        }

        /// <summary>Ride the highway to another district (a short travel card), arriving at its west end on the bike.</summary>
        public IEnumerator TravelTo(string districtId)
        {
            if (travelling) yield break;
            travelling = true;
            var gm = GameManager.Instance;
            InputLock.Lock("travel", false);
            if (Riding) { Bike.controllable = false; }
            yield return gm.Fader.FadeTo(1f, 0.6f);
            var d = CaseRoute.DistrictById(districtId);
            var card = StartCoroutine(CinematicUI.Instance.TitleCard(d.name.ToUpperInvariant(), $"via Shahrah-e-Faisal  -  {d.road}", 1.0f, 0.5f));
            var target = Block(districtId);
            foreach (var kv in blocks) kv.Value.root.gameObject.SetActive(kv.Key == districtId);
            CurrentDistrict = districtId;
            float roadZ = RoadZ(districtId);
            if (!Riding) Mount();
            Bike.roadZ = roadZ;
            Bike.transform.SetPositionAndRotation(new Vector3(-100f, 0, roadZ - 2.5f), Quaternion.Euler(0, 90, 0));
            SetBikeYaw(90f);
            Bike.speed = 9f;
            if (Destination != null) SetDestination(Destination);   // rebuild the beacon in the new block
            yield return new WaitForSeconds(2.4f);
            InputLock.Unlock("travel");
            Bike.controllable = true;
            yield return gm.Fader.FadeTo(0f, 0.8f);
            travelling = false;
            RefreshObjective();
        }

        /// <summary>Tests and loading: put the detective in a district on foot without the card.</summary>
        public void JumpTo(string districtId)
        {
            Block(districtId);
            foreach (var kv in blocks) kv.Value.root.gameObject.SetActive(kv.Key == districtId);
            CurrentDistrict = districtId;
            if (Destination != null) SetDestination(Destination);
        }

        /// <summary>Tests: the place where the current destination's giver stands.</summary>
        public bool DestinationSpot(out Vector3 pos)
        {
            pos = default;
            if (Destination == null) return false;
            if (witness) { pos = witness.transform.position; return true; }
            return VenueSpot(Destination.venue, out pos, out _);
        }

        /// <summary>Tests: talk to whoever holds the envelope.</summary>
        public void TestTalkToDestination()
        {
            if (Destination == null) return;
            if (Destination.kind == LeadKind.Person && witness && !IsRiddler(Destination)) StartHandoff(witness, Destination.person.name, true);
            else TalkToWorker(Destination.venue);
        }

        // ================================================================== frame

        void Update()
        {
            bool busy = runner.IsPlaying || ComputerUI.IsOpen || travelling || travelMenu;
            if (Riding)
            {
                Bike.controllable = !busy && !InputLock.PlayerLocked;
                if (!busy)
                {
                    bool slow = Mathf.Abs(Bike.speed) < 3f;
                    HUD.Instance?.SetPrompt(slow ? "Get off the bike" : null);
                    var kb = Keyboard.current;
                    if (slow && kb != null && kb.eKey.wasPressedThisFrame) Dismount();
                    // the highway at the east end of every district's road
                    if (Riding && Bike.transform.position.x > 99f && Bike.speed > 0.5f) OpenTravelMenu();
                }
            }
            else if (!busy && !InputLock.PlayerLocked)
            {
                var kb = Keyboard.current;
                if (kb != null && kb.bKey.wasPressedThisFrame && player.transform.position.z > -100f) CallBike();
            }
            objectiveTimer -= Time.deltaTime;
            if (objectiveTimer <= 0f && Destination != null && !busy) { objectiveTimer = 0.5f; RefreshObjective(); }
        }
    }

    /// <summary>Keeps a world-space label turned to the camera.</summary>
    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var c = Camera.main; if (!c) return;
            var d = transform.position - c.transform.position; d.y = 0;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }
    }
}
