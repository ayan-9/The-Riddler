using System.Collections;
using Riddler.Audio;
using Riddler.Characters;
using Riddler.Cinematics;
using Riddler.Core;
using Riddler.UI;
using Riddler.Util;
using Riddler.World;
using UnityEngine;

namespace Riddler.Missions
{
    /// <summary>
    /// Mission 24 - THE RIDDLER. The roof of Universal Heights, Gulistan-e-Johar: Bilal's team got there first
    /// (the detective phoned him the moment riddle 20 was solved). Bilal holds the masked man;
    /// the detective tears off the mask. The motive, the "Batman" line, the detective's breakdown,
    /// the laugh, the explosion across the city, and the last riddle that starts Mission 25.
    /// </summary>
    public class ConfrontationDirector : MonoBehaviour
    {
        Transform world;
        Rooftop roof;
        HumanoidRig det, riddler, officer;
        CinematicCamera cam;
        CinematicRunner runner;
        CineKit kit;
        GameManager gm;
        Transform mask;

        void Start()
        {
            gm = GameManager.Instance;
            gm.CinematicPreviewRequested = false;
            gm.Fader.Set(1f);
            InputLock.GameplayCursor = true;   // hidden cursor while the film plays
            InputLock.ApplyCursor();

            world = new GameObject("World").transform;
            Atmosphere.Setup(LightPreset.RooftopNight, world);
            roof = RooftopBuilder.Build(world);
            var c = Atmosphere.CreateCamera(null, roof.detectiveStart.position + new Vector3(0, 3, -4), Vector3.zero);
            cam = c.gameObject.AddComponent<CinematicCamera>();
            kit = new CineKit(this, cam);
            runner = gameObject.AddComponent<CinematicRunner>();
            Atmosphere.CinematicDof(true);
            var q = gm.Settings.quality;
            RainFX.Create(c.transform, q == QualityTier.Low ? 600 : 1200, world);
            AudioManager.Instance.PlayLoop("rain", 0.3f);
            AudioManager.Instance.PlayLoop("traffic", 0.15f);

            det = CineKit.Actor(CharacterCatalog.Detective(), world, roof.detectiveStart.position, 90f);
            riddler = CineKit.Actor(CharacterCatalog.Riddler(true), world, roof.riddlerMark.position, 180f);
            officer = CineKit.Actor(CharacterCatalog.Officer(), world, roof.officerMark.position, 180f);
            mask = riddler.maskObject;
            var rA = CineKit.Anim(riddler);
            rA.gesture = Gesture.Restrained; rA.expression = Expression.Neutral;
            var oA = CineKit.Anim(officer);
            oA.gesture = Gesture.Reach; oA.expression = Expression.Angry; oA.lookTarget = riddler.head;

            runner.Play(Script(), Finish, null);
        }

        void Finish()
        {
            kit.StopAll();
            AudioManager.Instance.StopMusic();
            gm.LoadScene(SceneIds.Finale);   // mission 25: the countdown
        }

        IEnumerator Script()
        {
            var ui = CinematicUI.Instance;
            var dA = CineKit.Anim(det); var rA = CineKit.Anim(riddler); var oA = CineKit.Anim(officer);
            AudioManager.Instance.PlayMusic("music_suspense", 0.6f);

            // --- 1. Crane down from the skyline to the rooftop: a man in a mask, held by police.
            Vector3 rEye = riddler.EyePoint;
            cam.Move(rEye + new Vector3(14, 12, 18), rEye + new Vector3(0, -1, 0), rEye + new Vector3(4.5f, 1.2f, 5.5f), rEye, 9f, 50f, 40f);
            StartCoroutine(gm.Fader.FadeTo(0f, 2.5f));
            kit.Par(ui.TitleCard("MISSION 24", "THE RIDDLER", 2.5f, 1.4f, Fonts.UI));
            rA.gesture = Gesture.Restrained; rA.lookPoint = riddler.transform.position + riddler.transform.forward * 2 + Vector3.down;   // head bowed
            yield return new WaitForSeconds(6.5f);

            // --- 2. The rooftop door bangs open. The detective walks out of the stairwell.
            AudioManager.Play3D("door", roof.exitDoor.position, 1f, 2f, 30f);
            cam.Cut(roof.riddlerMark.position + new Vector3(-0.6f, 1.5f, 1.2f), det.EyePoint, 42f);   // over the Riddler's shoulder
            dA.expression = Expression.Determined;
            kit.Par(CineKit.Walk(det, 1.35f, roof.detectiveStart.position + new Vector3(2.5f, 0, 1.5f), roof.detectiveMark.position));
            yield return new WaitForSeconds(2.5f);
            cam.Move(det.EyePoint + new Vector3(-1.2f, 0.1f, -1.4f), det.EyePoint + new Vector3(2, 0, 3),
                     roof.detectiveMark.position + new Vector3(-0.5f, 1.65f, -1.3f), rEye, 4.5f, 45f, 38f);   // tracking behind him
            yield return new WaitForSeconds(4.5f);
            CineKit.Face(det, riddler.transform.position);
            dA.lookTarget = riddler.head;
            oA.lookTarget = det.head;

            // CF_D01 - "Look at me." He tears off the mask.
            kit.Close(det, 0.85f, 15f, -0.05f, 32f);
            yield return DialoguePlayer.Say("CF_D01", det);
            dA.gesture = Gesture.Reach;
            kit.OTS(det, riddler, 1f, 36f);
            yield return new WaitForSeconds(0.55f);
            AudioManager.Play3D("whoosh", rEye, 0.7f);
            if (mask)
            {
                mask.SetParent(null, true);
                var rb = mask.gameObject.AddComponent<Rigidbody>();
                var col = mask.gameObject.AddComponent<SphereCollider>(); col.radius = 0.1f; col.center = new Vector3(0, 0.12f, 0);
                rb.mass = 0.3f;
                rb.AddForce((det.transform.right * 0.6f + Vector3.up * 0.4f) * 1.2f, ForceMode.Impulse);
                rb.AddTorque(Random.onUnitSphere * 0.2f, ForceMode.Impulse);
            }
            dA.gesture = Gesture.FistsClenched;
            rA.lookPoint = null; rA.lookTarget = det.head; rA.expression = Expression.Smirk;
            yield return new WaitForSeconds(0.4f);
            // the reveal: slow push onto the face nobody has seen
            AudioManager.Instance.SetMusicLevel(0.25f);
            kit.PushIn(riddler, 1.4f, 0.7f, -10f, 5f, 30f, -0.05f);
            yield return new WaitForSeconds(4.6f);

            // CF_D02
            kit.OTS(riddler, det, -1f, 34f);
            yield return DialoguePlayer.Say("CF_D02", det);

            // CF_R01 - CF_R05: the motive
            kit.Close(riddler, 0.95f, -15f, 0f, 32f);
            yield return DialoguePlayer.Say("CF_R01", riddler, true, true);
            rA.lookTarget = null; rA.lookPoint = riddler.EyePoint + riddler.transform.forward * 3f + Vector3.down * 1.2f;   // eyes drop
            AudioManager.Instance.PlayMusic("music_grief", 0.4f);
            kit.PushIn(riddler, 1.1f, 0.75f, 20f, 9f, 30f);
            yield return DialoguePlayer.Say("CF_R02", riddler, true, true);
            kit.TwoShot(det, riddler, 3.0f, 1f, 40f);
            yield return DialoguePlayer.Say("CF_R03", riddler, true, true);
            rA.lookPoint = null; rA.lookTarget = det.head; rA.shake = 0.5f;
            kit.Close(riddler, 0.8f, -8f, -0.04f, 30f);
            cam.handheld = 0.7f;
            yield return DialoguePlayer.Say("CF_R04", riddler, true, true);
            cam.handheld = 0.35f; rA.shake = 0.15f;
            kit.Close(det, 0.85f, 20f, 0f, 30f);       // the detective hears his own story
            dA.expression = Expression.Grief;
            yield return new WaitForSeconds(1.6f);
            kit.PushIn(riddler, 1.0f, 0.7f, 5f, 8f, 30f);
            yield return DialoguePlayer.Say("CF_R05", riddler, true, true);

            // CF_R06 - "You are the Batman of this story..."
            AudioManager.Instance.SetMusicLevel(0.15f);
            rA.shake = 0;
            kit.PushIn(riddler, 0.9f, 0.45f, -3f, 9f, 28f);
            yield return DialoguePlayer.Say("CF_R06", riddler, true, true);

            // CF_D03
            dA.expression = Expression.Shocked; dA.gesture = Gesture.None;
            kit.Close(det, 0.7f, -15f, 0f, 28f);
            yield return DialoguePlayer.Say("CF_D03", det);

            // CF_R07 - "I chose you." Slow orbit round both men.
            AudioManager.Instance.PlayMusic("music_suspense", 0.5f);
            Vector3 mid = (det.EyePoint + riddler.EyePoint) / 2;
            cam.Move(mid + new Vector3(2.6f, 0.2f, -1.6f), mid, mid + new Vector3(2.8f, 0.3f, 1.6f), mid, 13f, 38f, 34f);
            yield return DialoguePlayer.Say("CF_R07", riddler, true, true);

            // CF_D04 - "WHY? WHY? WHYYYY?"
            dA.expression = Expression.Rage; dA.shake = 1f; cam.handheld = 1.1f;
            kit.Close(det, 0.75f, 10f, -0.12f, 30f);
            cam.Shake(1.2f, 2.5f);
            yield return DialoguePlayer.Say("CF_D04", det);
            dA.gesture = Gesture.HandsOnHead; dA.shake = 0.6f;

            // CF_R08 - the laugh. Low angle.
            cam.handheld = 0.5f;
            rA.gesture = Gesture.Laugh;
            cam.Cut(riddler.EyePoint + riddler.transform.forward * 1.1f + Vector3.down * 0.55f + riddler.transform.right * 0.2f, riddler.EyePoint, 34f);
            kit.Par(DelayedSay("CF_R08", riddler));
            yield return new WaitForSeconds(2.6f);

            // --- 3. Across the city, a building erupts.
            Vector3 boom = roof.explosionPoint.position;
            ExplosionFX.Spawn(boom, this, cam.transform);
            cam.Cut(riddler.EyePoint + (riddler.EyePoint - boom).normalized * 2.4f + Vector3.up * 0.25f + riddler.transform.right * -0.8f, Vector3.Lerp(riddler.EyePoint, boom, 0.05f), 46f);
            AudioManager.Instance.StopMusic();
            yield return new WaitForSeconds(1.3f);    // the sound arrives late
            AudioManager.Instance.Play2D("explosion", 1f, 0.85f);
            cam.Shake(2.5f, 2.2f);
            AudioManager.Instance.Play2D("glass", 0.35f, 0.9f);
            dA.gesture = Gesture.None; dA.shake = 0; dA.lookTarget = null; dA.lookPoint = boom; dA.expression = Expression.Shocked;
            oA.lookTarget = null; oA.lookPoint = boom; oA.expression = Expression.Shocked;
            yield return new WaitForSeconds(2.2f);
            kit.Close(det, 0.9f, 30f, 0f, 32f);
            yield return new WaitForSeconds(1.0f);

            // CF_D05
            dA.lookPoint = null; dA.lookTarget = riddler.head;
            kit.Par(CineKit.Turn(det, riddler.transform.position, 0.6f));
            yield return DialoguePlayer.Say("CF_D05", det);

            // CF_R09 - CF_R11: the last riddle
            rA.gesture = Gesture.Restrained;
            AudioManager.Instance.PlayMusic("music_suspense", 0.45f);
            kit.OTS(det, riddler, 1f, 34f);
            yield return DialoguePlayer.Say("CF_R09", riddler, true, true);
            kit.Close(riddler, 0.85f, 12f, 0f, 30f);
            yield return DialoguePlayer.Say("CF_R10", riddler, true, true);
            AudioManager.Instance.SetMusicLevel(0.2f);
            kit.PushIn(riddler, 0.8f, 0.36f, 0f, 14f, 28f);
            yield return DialoguePlayer.Say("CF_R11", riddler, true, true);

            // CF_D06 - he knows.
            dA.expression = Expression.Determined;
            kit.Close(det, 0.65f, -10f, 0f, 28f);
            yield return new WaitForSeconds(0.6f);
            yield return DialoguePlayer.Say("CF_D06", det);

            // --- 4. He runs. The Riddler smiles at his back.
            dA.lookTarget = null;
            kit.Par(CineKit.Walk(det, 5.2f, roof.detectiveMark.position + new Vector3(-2.5f, 0, -1.5f), roof.exitDoor.position));
            cam.Cut(riddler.EyePoint + riddler.transform.forward * 0.9f + riddler.transform.right * 0.25f, riddler.EyePoint, 30f);
            rA.lookTarget = det.head; rA.expression = Expression.Smirk;
            AudioManager.Instance.PlayMusic("music_suspense", 0.7f);
            yield return new WaitForSeconds(2.0f);
            AudioManager.Play3D("door", roof.exitDoor.position, 0.9f, 2f, 30f);
            cam.MoveTo(riddler.EyePoint + new Vector3(6, 4, 8), riddler.EyePoint + Vector3.forward * 20, 6f, 50f);
            yield return new WaitForSeconds(3.5f);
            yield return gm.Fader.FadeTo(1f, 1.6f);
            yield return ui.TitleCard("MISSION 25", "THE LAST QUESTION", 3f, 1.4f, Fonts.UI, true);
        }

        IEnumerator DelayedSay(string id, HumanoidRig r)
        {
            yield return DialoguePlayer.Say(id, r, true, true);
        }
    }
}
