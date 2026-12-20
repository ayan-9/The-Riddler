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
    /// Post-story epilogue. Director Zara Malik's office at dusk. She is at her desk; he comes in and sits.
    /// They talk, she slides her bag across the desk, he takes the card out of it. A music cue plays over the card (joker_card_theme). He leaves the card on her desk.
    /// The Joker is a different character from the Riddler and appears only here, as a card and its theme.
    /// </summary>
    public class JokerEndingDirector : MonoBehaviour
    {
        Transform world;
        Office office;
        HumanoidRig det, director;
        CinematicCamera cam;
        CinematicRunner runner;
        CineKit kit;
        GameManager gm;
        Transform bag, flap, card;

        void Start()
        {
            gm = GameManager.Instance;
            gm.CinematicPreviewRequested = false;
            gm.Fader.Set(1f);
            InputLock.GameplayCursor = true;   // hidden cursor while the film plays
            InputLock.ApplyCursor();

            world = new GameObject("World").transform;
            Atmosphere.Setup(LightPreset.OfficeDusk, world);
            office = OfficeBuilder.Build(world);
            var c = Atmosphere.CreateCamera(null, new Vector3(-3.4f, 2.3f, 2.9f), Vector3.zero);
            cam = c.gameObject.AddComponent<CinematicCamera>();
            kit = new CineKit(this, cam);
            runner = gameObject.AddComponent<CinematicRunner>();
            Atmosphere.CinematicDof(true);
            AudioManager.Instance.PlayLoop("traffic", 0.12f);

            det = CineKit.Actor(CharacterCatalog.Detective(), world, office.detectiveStart.position, 0f);
            director = CineKit.Actor(CharacterCatalog.Director(), world, office.directorSeat.position, 0f);
            director.transform.rotation = office.directorSeat.rotation;
            CineKit.Anim(director).sitting = true;
            bag = Props.Handbag(world, out flap);
            PropFollow.Release(bag, office.desk, office.desk.InverseTransformPoint(office.bagStart.position), new Vector3(0, 20, 0));
            card = Props.Card(world);
            card.gameObject.SetActive(false);
            keyDefault = kit.keyIntensity; rimDefault = kit.rimIntensity;

            runner.Play(Script(), Finish, null);
        }

        void Finish()
        {
            kit.StopAll();
            AudioManager.Instance.StopMusic();
            gm.LoadScene(SceneIds.MainMenu);
        }

        IEnumerator Script()
        {
            var ui = CinematicUI.Instance;
            var dA = CineKit.Anim(det); var wA = CineKit.Anim(director);
            var room = office.root;
            Vector3 files = office.desk.TransformPoint(new Vector3(0f, 0.8f, 0.08f));
            AudioManager.Instance.PlayMusic("music_ending", 0.5f);

            // --- 1. Dusk. Director Malik at her desk, reading a file.
            wA.lookPoint = files;
            wA.expression = Expression.Tired;
            Vector3 wEye = director.EyePoint;
            cam.Move(new Vector3(-3.0f, 2.2f, 2.6f), wEye, new Vector3(-1.4f, 1.6f, 1.7f), wEye, 9f, 44f, 36f);
            StartCoroutine(gm.Fader.FadeTo(0f, 3f));
            kit.Par(ui.TitleCard("EPILOGUE", "SINDH POLICE CYBER CRIME CELL", 3f, 1.6f, Fonts.UI));
            yield return new WaitForSeconds(5.5f);

            // --- 2. A knock. He comes in. She looks up, and nods at the chair.
            AudioManager.Play3D("knock", office.doorMark.position + Vector3.up * 1.4f, 0.6f, 2f, 15f);
            yield return new WaitForSeconds(0.8f);
            Vector3 approach = room.TransformPoint(new Vector3(0.3f, 0f, -0.85f));
            kit.Par(CineKit.Walk(det, 1.15f, office.doorMark.position, room.TransformPoint(new Vector3(-0.8f, 0f, -1.5f)), approach));
            // past her shoulder, toward the door
            cam.Cut(wEye + new Vector3(0.45f, 0.1f, 0.55f), office.doorMark.position + Vector3.up * 1.5f, 40f);
            yield return new WaitForSeconds(1.6f);
            wA.lookPoint = null; wA.lookTarget = det.head;
            yield return new WaitForSeconds(2.0f);
            wA.gesture = Gesture.PalmOut;          // "sit"
            yield return new WaitForSeconds(1.0f);
            wA.gesture = Gesture.None;
            while (Vector3.Distance(Flat(det.transform.position), Flat(approach)) > 0.08f) yield return null;
            // he sits (on her close-up, so the sit itself stays off camera)
            kit.Close(director, 0.95f, -20f, 0f, 32f);
            yield return CineKit.Turn(det, office.visitorSeat.position + office.visitorSeat.forward, 0.4f);
            yield return Slide(det.transform, office.visitorSeat.position, office.visitorSeat.rotation, 0.5f);
            dA.sitting = true;
            yield return new WaitForSeconds(1.2f);
            dA.lookTarget = director.head; dA.expression = Expression.Tired;
            wA.expression = Expression.Neutral;

            // --- 3. The conversation.
            kit.OTS(det, director, 1f, 34f);
            yield return DialoguePlayer.Say("JK_W03", director);
            kit.Close(det, 0.9f, 20f, 0f, 32f);
            yield return DialoguePlayer.Say("JK_D03", det);
            kit.OTS(det, director, 1f, 32f);
            yield return DialoguePlayer.Say("JK_W04", director);
            kit.Close(director, 0.9f, -15f, 0f, 30f);
            yield return DialoguePlayer.Say("JK_W05", director);
            kit.Close(det, 0.9f, 25f, 0f, 32f);
            yield return DialoguePlayer.Say("JK_D04", det);
            kit.Close(director, 0.85f, -20f, 0f, 30f);
            yield return DialoguePlayer.Say("JK_W06", director);
            kit.Close(det, 0.85f, 15f, 0f, 30f);
            yield return DialoguePlayer.Say("JK_D05", det);
            kit.OTS(det, director, 1f, 30f);
            yield return DialoguePlayer.Say("JK_W07", director);
            dA.lookTarget = null; dA.lookPoint = det.EyePoint + det.transform.forward * 1.2f + Vector3.down * 0.6f;
            kit.PushIn(det, 1.0f, 0.75f, 18f, 6f, 30f, -0.05f);
            yield return DialoguePlayer.Say("JK_D06", det);
            dA.lookPoint = null; dA.lookTarget = director.head;
            kit.Close(director, 0.9f, -15f, 0f, 30f);
            yield return DialoguePlayer.Say("JK_W08", director);
            kit.Close(det, 0.85f, 20f, 0f, 30f);
            yield return DialoguePlayer.Say("JK_D07", det);
            kit.OTS(det, director, 1f, 32f);
            yield return DialoguePlayer.Say("JK_W09", director);
            yield return DialoguePlayer.Say("JK_W01", director);

            // --- 4. She sets her bag on the desk and slides it across to him.
            wA.gesture = Gesture.Reach;
            wA.lookPoint = office.bagDrop.position; wA.lookTarget = null;
            kit.TwoShot(det, director, 2.6f, -1f, 38f, -0.2f);
            yield return new WaitForSeconds(0.7f);
            PropFollow.Release(bag, office.desk, office.desk.InverseTransformPoint(office.bagDrop.position), new Vector3(0, 90, 0));
            AudioManager.Play3D("bag", bag.position, 0.5f);
            yield return new WaitForSeconds(0.4f);
            yield return Slide(bag, office.bagPass.position, bag.rotation, 0.8f);
            wA.gesture = Gesture.None; wA.lookPoint = null; wA.lookTarget = det.head;
            dA.lookTarget = null; dA.lookPoint = bag.position;
            dA.gesture = Gesture.Reach;
            yield return new WaitForSeconds(0.8f);

            // --- 5. He opens it. Inside, a card.
            dA.gesture = Gesture.OpenBag;
            PropFollow.HoldBetween(bag, det.lHand, det.rHand, det.transform, new Vector3(0, -0.2f, 0.02f), Vector3.zero);
            yield return new WaitForSeconds(0.45f);
            Vector3 bagTop = bag.position + Vector3.up * 0.22f;
            dA.lookPoint = bagTop;
            Vector3 bagCam = bagTop + det.transform.right * 0.6f + det.transform.forward * 0.12f + Vector3.up * 0.42f;   // beside him, looking down at the bag in his lap
            cam.Cut(bagCam, bagTop, 34f);
            kit.LightAt(bagTop, bagCam);
            yield return new WaitForSeconds(0.5f);
            AudioManager.Play3D("bag", bag.position, 0.6f);
            yield return OpenFlap(0.7f);
            yield return new WaitForSeconds(0.6f);
            card.gameObject.SetActive(true);
            // the card's theme starts the moment it comes out of the bag (Resources/Audio/joker_card_theme)
            float themeStart = Time.time;
            float themeLength = AudioManager.Instance.PlayCue("joker_card_theme", 0.45f);
            PropFollow.HoldInHand(card, det.rHand, det.transform, new Vector3(0f, -0.175f, 0.035f), det.head);
            dA.gesture = Gesture.HoldUp;
            AudioManager.Instance.SetMusicLevel(0.0f);
            yield return new WaitForSeconds(0.9f);
            PropFollow.Release(bag, office.desk, office.desk.InverseTransformPoint(office.bagAside.position), new Vector3(0, 70, 0));

            // insert: the card in his fingers, from his eyes. Soft light, so the face of the card reads.
            float t0 = Time.time;
            while (Time.time - t0 < 0.2f) yield return null;
            Vector3 eye = det.EyePoint;
            Vector3 cardPos = card.position;
            dA.lookPoint = cardPos;
            Vector3 pov = eye + (cardPos - eye).normalized * 0.06f + Vector3.up * 0.02f;
            cam.Move(pov, cardPos, Vector3.Lerp(pov, cardPos, 0.35f), cardPos, 6f, 30f, 24f);
            CardLight(cardPos, pov);

            // --- 6. The theme plays over the card. The lights stutter.
            yield return new WaitForSeconds(1.2f);
            kit.Par(Flicker(Mathf.Max(2f, themeLength - (Time.time - themeStart))));
            while (Time.time - themeStart < themeLength + 0.3f) yield return null;
            dA.expression = Expression.Determined;
            kit.keyIntensity = keyDefault; kit.rimIntensity = rimDefault;

            // JK_D01
            kit.Close(det, 0.8f, 15f, 0f, 30f);
            dA.lookPoint = null; dA.lookTarget = director.head;
            AudioManager.Instance.PlayMusic("music_ending", 0.35f);
            yield return DialoguePlayer.Say("JK_D01", det);

            // He lays the card on her desk, face up, right in front of him.
            dA.gesture = Gesture.Reach; dA.lookTarget = null; dA.lookPoint = office.cardRest.position;
            wA.lookTarget = null; wA.lookPoint = office.cardRest.position;
            kit.TwoShot(det, director, 2.6f, -1f, 38f, -0.2f);
            yield return new WaitForSeconds(0.9f);
            PropFollow.Release(card, office.cardRest, Vector3.zero, new Vector3(90, 0, 0));
            if (office.deskLamp) { office.deskLamp.range = 1.5f; office.deskLamp.intensity *= 0.4f; }   // keep the lamp's pool from burning out the card
            AudioManager.Play3D("click", card.position, 0.2f, 1f, 6f, 0.6f);
            yield return new WaitForSeconds(0.6f);
            dA.gesture = Gesture.None;
            Vector3 cr = office.cardRest.position;
            Vector3 cardCam = cr + room.TransformDirection(new Vector3(-0.2f, 0.42f, -0.2f));
            cam.Cut(cardCam, cr, 30f);
            CardLight(cr, cardCam);
            yield return new WaitForSeconds(2.2f);
            kit.keyIntensity = keyDefault; kit.rimIntensity = rimDefault;

            // He stands and walks to the door. She stops him.
            dA.sitting = false;
            yield return new WaitForSeconds(0.6f);
            dA.lookPoint = null;
            kit.Par(CineKit.Walk(det, 1.15f, approach, room.TransformPoint(new Vector3(-0.8f, 0f, -1.5f)), office.doorMark.position));
            cam.Cut(room.TransformPoint(new Vector3(1.4f, 1.45f, -2.5f)), room.TransformPoint(new Vector3(-1.0f, 1.25f, -2.1f)), 54f);   // from the window corner, toward the door
            wA.lookPoint = null; wA.lookTarget = det.head; wA.expression = Expression.Sad;
            yield return new WaitForSeconds(3.4f);

            // JK_W02
            kit.Close(director, 1.0f, -20f, 0f, 32f);
            yield return DialoguePlayer.Say("JK_W02", director);

            // JK_D02 - at the door, half turned
            yield return CineKit.Turn(det, director.transform.position, 0.7f);
            dA.lookTarget = director.head; dA.expression = Expression.Neutral;
            kit.Close(det, 1.1f, 25f, 0f, 34f);
            yield return DialoguePlayer.Say("JK_D02", det);

            // He's gone. Push in on the card.
            dA.lookTarget = null;
            kit.Par(CineKit.Walk(det, 1.3f, office.detectiveStart.position));
            Vector3 cp = office.cardRest.position;
            cam.Move(cp + room.TransformDirection(new Vector3(-0.9f, 0.9f, -0.5f)), cp, cp + room.TransformDirection(new Vector3(-0.12f, 0.3f, -0.08f)), cp, 9f, 36f, 26f);
            CardLight(cp, cp + room.TransformDirection(new Vector3(-0.3f, 0.5f, -0.2f)));
            AudioManager.Instance.SetMusicLevel(0.6f);
            yield return new WaitForSeconds(6.5f);
            yield return gm.Fader.FadeTo(1f, 2f);
            yield return ui.TitleCard("THE END", "", 3f, 1.6f, Fonts.Title);
        }

        float keyDefault, rimDefault;

        /// <summary>Gentle light on the card: the cinema key is far too strong for a small white card.</summary>
        void CardLight(Vector3 subject, Vector3 camPos)
        {
            kit.keyIntensity = 0.55f; kit.rimIntensity = 0.3f;
            kit.LightAt(subject, camPos);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        static IEnumerator Slide(Transform t, Vector3 to, Quaternion rot, float time)
        {
            Vector3 from = t.position; Quaternion r0 = t.rotation;
            for (float e = 0; e < time; e += Time.deltaTime)
            {
                float u = Mathf.SmoothStep(0, 1, e / time);
                t.SetPositionAndRotation(Vector3.Lerp(from, to, u), Quaternion.Slerp(r0, rot, u));
                yield return null;
            }
            t.SetPositionAndRotation(to, rot);
        }

        IEnumerator OpenFlap(float time)
        {
            float t = 0;
            while (t < time)
            {
                t += Time.deltaTime;
                flap.localRotation = Quaternion.Euler(110f * Mathf.SmoothStep(0, 1, t / time), 0, 0);
                yield return null;
            }
        }

        IEnumerator Flicker(float time)
        {
            float t = 0;
            float lampI = office.deskLamp.intensity, ceilI = office.ceiling.intensity;
            while (t < time)
            {
                t += Time.deltaTime;
                bool off = Random.value < 0.18f;
                office.deskLamp.intensity = off ? lampI * 0.1f : lampI * Random.Range(0.8f, 1.05f);
                office.ceiling.intensity = off ? 0.05f : ceilI * Random.Range(0.7f, 1f);
                yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            }
            office.deskLamp.intensity = lampI; office.ceiling.intensity = ceilI;
        }
    }
}
