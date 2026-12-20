using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using Riddler.Characters;
using Riddler.Cinematics;
using Riddler.Util;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Riddler.Tests
{
    /// <summary>
    /// Renders the four leads side by side (full body) and as head-and-shoulders portraits,
    /// for comparing against the character concept sheet. Output: RIDDLER_CAPTURE_DIR/lineup_*.png
    /// </summary>
    [Category("Capture"), Explicit]
    public class CharacterLineup
    {
        static string Dir => Environment.GetEnvironmentVariable("RIDDLER_CAPTURE_DIR") ?? Application.temporaryCachePath;

        static void Shot(Camera cam, string name, int w, int h)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32);
            var req = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = rt };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(cam, req))
                UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam, req);
            else { cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; }
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            var a = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = a;
            RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG());
            Object.Destroy(tex);
        }

        static Light L(Vector3 pos, Color c, float intensity, float range)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.type = LightType.Point; l.transform.position = pos; l.color = c; l.intensity = intensity; l.range = range;
            return l;
        }

        [UnityTest]
        public IEnumerator Lineup()
        {
            var scene = SceneManager.CreateScene("Lineup");
            SceneManager.SetActiveScene(scene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.22f, 0.25f);
            var root = new GameObject("Lineup").transform;
            Prim.Box("Floor", root, new Vector3(0, -0.05f, 0), new Vector3(12, 0.1f, 6), MatLib.Lit(new Color(0.08f, 0.08f, 0.09f), 0.3f));
            Prim.Box("Backdrop", root, new Vector3(0, 2, 1.2f), new Vector3(12, 4, 0.1f), MatLib.Lit(new Color(0.1f, 0.11f, 0.13f), 0.1f));

            var looks = new[] { CharacterCatalog.Detective(), CharacterCatalog.Officer(), CharacterCatalog.Director(), CharacterCatalog.Riddler(true) };
            var names = new[] { "detective", "officer", "director", "riddler" };
            var rigs = new HumanoidRig[4];
            for (int i = 0; i < 4; i++)
            {
                float x = -1.65f + i * 1.1f;
                rigs[i] = CineKit.Actor(looks[i], root, new Vector3(x, 0, 0), 180f);
                L(new Vector3(x - 0.9f, 2.0f, -1.6f), new Color(1f, 0.92f, 0.82f), 2.2f, 4f);   // key
                L(new Vector3(x + 0.7f, 2.0f, 0.8f), new Color(0.55f, 0.65f, 0.9f), 1.6f, 3f);  // rim
            }
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            for (int f = 0; f < 30; f++) yield return null;

            cam.fieldOfView = 34f;
            cam.transform.SetPositionAndRotation(new Vector3(0, 1.05f, -6.2f), Quaternion.Euler(4, 0, 0));
            Shot(cam, "lineup_full", 1600, 900);
            for (int i = 0; i < 4; i++)
            {
                var head = rigs[i].head.position + Vector3.up * 0.06f;
                cam.fieldOfView = 26f;
                cam.transform.SetPositionAndRotation(head + new Vector3(0.12f, -0.12f, -1.55f), Quaternion.LookRotation(head + Vector3.down * 0.18f - (head + new Vector3(0.12f, -0.12f, -1.55f))));
                Shot(cam, "lineup_" + names[i], 600, 800);
            }
            var unmasked = CineKit.Actor(CharacterCatalog.Riddler(false), root, new Vector3(4.5f, 0, 0), 180f);
            L(new Vector3(3.6f, 2.0f, -1.6f), new Color(1f, 0.92f, 0.82f), 2.2f, 4f);
            for (int f = 0; f < 10; f++) yield return null;
            var hh = unmasked.head.position + Vector3.up * 0.06f;
            cam.transform.SetPositionAndRotation(hh + new Vector3(0.12f, -0.12f, -1.55f), Quaternion.LookRotation(hh + Vector3.down * 0.18f - (hh + new Vector3(0.12f, -0.12f, -1.55f))));
            Shot(cam, "lineup_riddler_unmasked", 600, 800);
        }
    }
}
