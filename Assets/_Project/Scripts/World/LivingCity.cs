using System.Collections.Generic;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.Util;
using UnityEngine;

namespace Riddler.World
{
    /// <summary>
    /// Central tick for ambient NPCs and vehicles with distance-based simulation: far agents update
    /// at a low rate and hide their renderers, so the street stays alive without costing much.
    /// </summary>
    public class CityAgents : MonoBehaviour
    {
        public static CityAgents Instance { get; private set; }
        public Transform viewer;
        public float fullRange = 45f, hideRange = 85f;
        readonly List<CityAgent> agents = new List<CityAgent>();
        int cursor;

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }
        public void Register(CityAgent a) => agents.Add(a);

        void Update()
        {
            if (!viewer) { var c = Camera.main; if (c) viewer = c.transform; else return; }
            Vector3 v = viewer.position;
            float dt = Time.deltaTime;
            // near agents every frame; far agents round-robin (~1/8 of them per frame)
            int farBudget = Mathf.Max(1, agents.Count / 8);
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (!a) continue;
                float d = (a.transform.position - v).sqrMagnitude;
                bool near = d < fullRange * fullRange;
                a.SetVisible(d < hideRange * hideRange);
                if (near) a.Tick(dt + a.pendingDt, true);
                else a.pendingDt += dt;
            }
            for (int k = 0; k < farBudget && agents.Count > 0; k++)
            {
                cursor = (cursor + 1) % agents.Count;
                var a = agents[cursor];
                if (a && a.pendingDt > 0) a.Tick(Mathf.Min(a.pendingDt, 1f), false);
            }
        }
    }

    public abstract class CityAgent : MonoBehaviour
    {
        internal float pendingDt;
        Renderer[] renderers; bool visible = true;

        protected virtual void Start()
        {
            renderers = GetComponentsInChildren<Renderer>();
            CityAgents.Instance?.Register(this);
        }

        public void SetVisible(bool v)
        {
            if (v == visible || renderers == null) return;
            visible = v;
            foreach (var r in renderers) if (r) r.enabled = v;
            var anim = GetComponent<HumanoidAnimator>(); if (anim) anim.enabled = v;
        }

        public void Tick(float dt, bool near) { pendingDt = 0; Step(dt, near); }
        protected abstract void Step(float dt, bool near);
    }

    /// <summary>A pedestrian walking a sidewalk route, pausing at shops, glancing at the player, giving way.</summary>
    public class Pedestrian : CityAgent
    {
        public List<Vector3> route = new List<Vector3>();
        public float speed = 1.3f;
        int idx; float wait; HumanoidAnimator anim; Transform player;
        float lookTimer;

        protected override void Start()
        {
            base.Start();
            anim = GetComponent<HumanoidAnimator>();
            var p = GameObject.FindWithTag("Player"); if (p) player = p.transform;
            idx = Random.Range(0, route.Count);
        }

        protected override void Step(float dt, bool near)
        {
            if (route.Count == 0) return;
            if (wait > 0)
            {
                wait -= dt; if (anim) anim.speed = 0;
                return;
            }
            Vector3 target = route[idx];
            Vector3 to = target - transform.position; to.y = 0;
            float spd = speed;
            if (player && near)
            {
                Vector3 toP = player.position - transform.position; toP.y = 0;
                float dp = toP.magnitude;
                if (dp < 1.3f && Vector3.Dot(toP.normalized, transform.forward) > 0.6f) spd = 0;   // give way
                lookTimer -= dt;
                if (anim) anim.lookTarget = dp < 5f && lookTimer > 0 ? player : null;
                if (dp < 5f && lookTimer < -6f) lookTimer = 2.5f;
            }
            if (to.magnitude < 0.4f)
            {
                idx = (idx + 1) % route.Count;
                if (Random.value < 0.3f) wait = Random.Range(2f, 7f);
                return;
            }
            var dir = to.normalized;
            transform.position += dir * spd * dt;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-6f * dt));
            if (anim) anim.speed = spd;
        }
    }

    /// <summary>A shopkeeper / vendor who stays put, gestures to passers-by and watches the player.</summary>
    public class Shopkeeper : CityAgent
    {
        HumanoidAnimator anim; Transform player; float t;
        protected override void Start()
        {
            base.Start(); anim = GetComponent<HumanoidAnimator>();
            var p = GameObject.FindWithTag("Player"); if (p) player = p.transform;
            t = Random.Range(0, 8f);
        }
        protected override void Step(float dt, bool near)
        {
            t += dt;
            if (!anim) return;
            anim.speed = 0;
            anim.lookTarget = player && near && (player.position - transform.position).sqrMagnitude < 36f ? player : null;
            float cycle = t % 11f;
            anim.gesture = cycle < 2.5f ? Gesture.Explain : cycle > 7f && cycle < 9f ? Gesture.ArmsCrossed : Gesture.None;
        }
    }

    public enum Signal { Green, Amber, Red }

    /// <summary>Signal controller for the main junction (main road vs side road).</summary>
    public class TrafficSignal : MonoBehaviour
    {
        public static TrafficSignal Instance { get; private set; }
        public float green = 12f, amber = 3f, red = 10f;
        public Signal Main { get; private set; } = Signal.Green;
        public readonly List<Renderer> mainLamps = new List<Renderer>();   // [r,a,g] per head
        float t;
        Material off, r, a, g;

        void Awake()
        {
            Instance = this;
            off = MatLib.Lit(Prim.Hex("161616"), 0.6f);
            r = MatLib.Emissive(Prim.Hex("FF2A1A"), Prim.Hex("FF2A1A"), 4f);
            a = MatLib.Emissive(Prim.Hex("FFB01A"), Prim.Hex("FFB01A"), 4f);
            g = MatLib.Emissive(Prim.Hex("2AFF7A"), Prim.Hex("2AFF7A"), 4f);
        }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            t += Time.deltaTime;
            float cyc = green + amber + red;
            float x = t % cyc;
            var s = x < green ? Signal.Green : x < green + amber ? Signal.Amber : Signal.Red;
            if (s != Main) { Main = s; Paint(); }
        }

        public void Paint()
        {
            for (int i = 0; i + 2 < mainLamps.Count; i += 3)
            {
                mainLamps[i].sharedMaterial = Main == Signal.Red ? r : off;
                mainLamps[i + 1].sharedMaterial = Main == Signal.Amber ? a : off;
                mainLamps[i + 2].sharedMaterial = Main == Signal.Green ? g : off;
            }
        }
    }

    /// <summary>
    /// A car, rickshaw or minibus driving a lane that loops out of sight in the fog. Stops at the red
    /// light, keeps distance from the vehicle ahead, brakes and honks for the player.
    /// </summary>
    public class Vehicle : CityAgent
    {
        public float dir = 1f;          // +1 eastbound (+X), -1 westbound
        public float laneZ;
        public float cruise = 9f;
        public float length = 4f;
        public float stopLineX;         // signal stop line for this lane
        public float wrap = 105f;
        float speed; float hornCooldown;
        Transform player;
        static readonly List<Vehicle> all = new List<Vehicle>();
        readonly List<Transform> wheels = new List<Transform>();

        protected override void Start()
        {
            base.Start(); all.Add(this); speed = cruise;
            var p = GameObject.FindWithTag("Player"); if (p) player = p.transform;
            foreach (Transform c in GetComponentsInChildren<Transform>()) if (c.name == "Wheel") wheels.Add(c);
        }
        void OnDestroy() => all.Remove(this);

        protected override void Step(float dt, bool near)
        {
            float x = transform.position.x;
            float target = cruise;
            // signal
            var sig = TrafficSignal.Instance;
            float toLine = (stopLineX - x) * dir;
            if (sig && sig.Main != Signal.Green && toLine > 0 && toLine < 14f)
                target = Mathf.Min(target, Mathf.Max(0, (toLine - 1f) * 1.2f));
            // car ahead
            foreach (var v in all)
            {
                if (v == this || Mathf.Abs(v.laneZ - laneZ) > 0.5f) continue;
                float gap = (v.transform.position.x - x) * dir - (v.length + length) * 0.5f;
                if (gap > 0 && gap < 12f) target = Mathf.Min(target, Mathf.Max(0, (gap - 2f) * 1.1f));
            }
            // player in the road
            if (player)
            {
                Vector3 rel = player.position - transform.position;
                float ahead = rel.x * dir;
                if (ahead > 0 && ahead < 9f && Mathf.Abs(rel.z) < 1.6f)
                {
                    target = 0;
                    hornCooldown -= dt;
                    if (hornCooldown <= 0 && near) { AudioManager.Play3D("horn", transform.position, 0.8f, 3f, 40f, Random.Range(0.9f, 1.1f)); hornCooldown = Random.Range(2.5f, 5f); }
                }
            }
            speed = Mathf.MoveTowards(speed, target, (target < speed ? 9f : 3f) * dt);
            x += speed * dir * dt;
            if (x * dir > wrap) x = -wrap * dir;
            transform.position = new Vector3(x, transform.position.y, laneZ);
            if (near) foreach (var w in wheels) w.Rotate(Vector3.up, -speed * dir * dt * 140f, Space.Self);
            if (near && Random.value < dt * 0.02f) AudioManager.Play3D("horn", transform.position, 0.5f, 3f, 50f, Random.Range(0.85f, 1.2f));
        }
    }
}
