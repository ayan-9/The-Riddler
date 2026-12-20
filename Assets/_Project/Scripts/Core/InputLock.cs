using System.Collections.Generic;
using UnityEngine;

namespace Riddler.Core
{
    /// <summary>
    /// Reference-counted lock on player control. Cinematics, the computer and menus each take a named
    /// lock; the player moves only when no lock is held. The cursor is freed while UI locks are held.
    /// </summary>
    public static class InputLock
    {
        static readonly HashSet<string> locks = new HashSet<string>();
        static readonly HashSet<string> cursorLocks = new HashSet<string>();

        public static bool PlayerLocked => locks.Count > 0;
        public static string Describe => string.Join(",", locks);

        public static void Lock(string owner, bool needsCursor)
        {
            locks.Add(owner);
            if (needsCursor) cursorLocks.Add(owner);
            ApplyCursor();
        }

        public static void Unlock(string owner)
        {
            locks.Remove(owner);
            cursorLocks.Remove(owner);
            ApplyCursor();
        }

        public static void Reset()
        {
            locks.Clear(); cursorLocks.Clear();
            ApplyCursor();
        }

        public static bool GameplayCursor { get; set; }

        public static void ApplyCursor()
        {
            bool free = cursorLocks.Count > 0 || !GameplayCursor;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }
    }
}
