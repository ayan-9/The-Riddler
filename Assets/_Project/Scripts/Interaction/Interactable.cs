using System;
using Riddler.Audio;
using UnityEngine;

namespace Riddler.Interaction
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(GameObject player);
    }

    /// <summary>Generic interactable: a prompt plus a callback. Needs a collider on this object or a child.</summary>
    public class Interactable : MonoBehaviour, IInteractable
    {
        public string prompt = "Examine";
        public bool enabledForPlayer = true;
        public bool oneShot;
        public Action<GameObject> onInteract;

        public string Prompt => prompt;
        public bool CanInteract => enabledForPlayer && isActiveAndEnabled;

        public void Interact(GameObject player)
        {
            onInteract?.Invoke(player);
            if (oneShot) enabledForPlayer = false;
        }

        public static Interactable Add(GameObject go, string prompt, Action<GameObject> action, bool oneShot = false)
        {
            var i = go.AddComponent<Interactable>();
            i.prompt = prompt; i.onInteract = action; i.oneShot = oneShot;
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
            return i;
        }
    }

    /// <summary>Hinged door that swings away from the player.</summary>
    public class Door : MonoBehaviour, IInteractable
    {
        public Transform hinge;
        public float openAngle = 95f;
        public bool locked;
        public string lockedText = "Locked";
        bool open; float cur, target;

        public string Prompt => locked ? lockedText : open ? "Close door" : "Open door";
        public bool CanInteract => true;

        public void Interact(GameObject player)
        {
            if (locked) { AudioManager.Play3D("error", transform.position, 0.4f); return; }
            SetOpen(!open, player ? player.transform.position : (Vector3?)null);
        }

        public void SetOpen(bool o, Vector3? from = null)
        {
            open = o;
            float sign = 1f;
            if (from.HasValue)
            {
                var local = hinge.InverseTransformPoint(from.Value);
                sign = local.z > 0 ? -1f : 1f;
            }
            target = open ? openAngle * sign : 0f;
            AudioManager.Play3D("door", transform.position, 0.8f);
        }

        void Update()
        {
            cur = Mathf.Lerp(cur, target, Time.deltaTime * 4f);
            if (hinge) hinge.localRotation = Quaternion.Euler(0, cur, 0);
        }
    }
}
