using UnityEngine;

namespace Riddler.Util
{
    /// <summary>Small helpers for assembling environments out of Unity's built-in meshes.</summary>
    public static class Prim
    {
        public static GameObject Make(PrimitiveType type, string name, Transform parent, Vector3 localPos,
            Vector3 scale, Material mat, bool collider = true, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            if (mat != null)
            {
                var r = go.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
            }
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            bool collider = true, Vector3? euler = null)
            => Make(PrimitiveType.Cube, name, parent, pos, size, mat, collider, euler);

        public static GameObject Cyl(string name, Transform parent, Vector3 pos, float diameter, float height,
            Material mat, bool collider = true, Vector3? euler = null)
            => Make(PrimitiveType.Cylinder, name, parent, pos, new Vector3(diameter, height * 0.5f, diameter), mat, collider, euler);

        public static GameObject Sphere(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            bool collider = false)
            => Make(PrimitiveType.Sphere, name, parent, pos, size, mat, collider);

        public static GameObject Capsule(string name, Transform parent, Vector3 pos, Vector3 size, Material mat,
            bool collider = false, Vector3? euler = null)
            => Make(PrimitiveType.Capsule, name, parent, pos, size, mat, collider, euler);

        public static GameObject Quad(string name, Transform parent, Vector3 pos, Vector2 size, Material mat,
            Vector3? euler = null)
            => Make(PrimitiveType.Quad, name, parent, pos, new Vector3(size.x, size.y, 1f), mat, false, euler);

        public static Transform Group(string name, Transform parent, Vector3 localPos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }

        public static Light PointLight(Transform parent, Vector3 pos, Color c, float intensity, float range, bool shadows = false)
        {
            var go = new GameObject("PointLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        public static Light SpotLight(Transform parent, Vector3 pos, Vector3 euler, Color c, float intensity,
            float range, float angle, bool shadows = false)
        {
            var go = new GameObject("SpotLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.55f;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return l;
        }

        public static void SetLayerRecursive(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) SetLayerRecursive(c.gameObject, layer);
        }

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            return c;
        }
    }
}
