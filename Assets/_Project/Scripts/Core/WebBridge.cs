using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Riddler.Core
{
    /// <summary>
    /// Browser features for the web build (downloads, real clipboard, file picker, save flushing).
    /// On desktop every call is a no-op or falls back, so callers can use it unconditionally.
    /// </summary>
    public class WebBridge : MonoBehaviour
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void RiddlerDownload(string name, byte[] data, int length, string mime);
        [DllImport("__Internal")] static extern void RiddlerCopyText(string text);
        [DllImport("__Internal")] static extern void RiddlerPickFiles(string go, string method);
        [DllImport("__Internal")] static extern void RiddlerSyncFS();
        public static bool IsWeb => true;
#else
        public static bool IsWeb => false;
#endif
        const string GoName = "[WebBridge]";
        static WebBridge instance;
        static Action<List<string>> pending;

        static WebBridge Instance
        {
            get
            {
                if (instance) return instance;
                var go = new GameObject(GoName); DontDestroyOnLoad(go);
                return instance = go.AddComponent<WebBridge>();
            }
        }

        public static void Download(string fileName, byte[] data, string mime = "application/octet-stream")
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RiddlerDownload(fileName, data, data.Length, mime);
#else
            Debug.Log($"[WebBridge] Download {fileName} ({data.Length} bytes) - web build only");
#endif
        }

        public static void CopyText(string text)
        {
            GUIUtility.systemCopyBuffer = text;   // in-game paste
#if UNITY_WEBGL && !UNITY_EDITOR
            RiddlerCopyText(text);                 // the browser's clipboard, for tools outside the game
#endif
        }

        /// <summary>Lets the player choose .json files; the callback gets their texts (empty when cancelled).</summary>
        public static void PickJsonFiles(Action<List<string>> done)
        {
            pending = done;
#if UNITY_WEBGL && !UNITY_EDITOR
            RiddlerPickFiles(Instance.gameObject.name, nameof(OnFilesPicked));
#else
            Instance.OnFilesPicked("");
#endif
        }

        /// <summary>Not normally needed: the web page sets autoSyncPersistentDataPath, so saves reach IndexedDB on their own.</summary>
        public static void SyncSaves()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            RiddlerSyncFS();
#endif
        }

        // called from JavaScript
        public void OnFilesPicked(string joined)
        {
            var list = new List<string>();
            if (!string.IsNullOrEmpty(joined)) list.AddRange(joined.Split('\u001e'));
            var cb = pending; pending = null;
            cb?.Invoke(list);
        }
    }
}
