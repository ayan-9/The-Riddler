using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>Full-screen black fade that persists across scene loads.</summary>
    public class ScreenFader : MonoBehaviour
    {
        Image img;
        public float Alpha => img ? img.color.a : 0f;

        public static ScreenFader Create(Transform persistentParent)
        {
            var c = UIFactory.Canvas("[Fader]", 1000, persistentParent);
            var f = c.gameObject.AddComponent<ScreenFader>();
            f.img = UIFactory.Panel(c.transform, "Black", Color.black);
            ((RectTransform)f.img.transform).Stretch();
            f.img.raycastTarget = false;
            return f;
        }

        public void Set(float a) { var c = img.color; c.a = a; img.color = c; img.raycastTarget = a > 0.5f; }

        public IEnumerator FadeTo(float a, float time)
        {
            float start = Alpha, t = 0;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                Set(Mathf.Lerp(start, a, t / time));
                yield return null;
            }
            Set(a);
        }
    }
}
