using System.IO;
using System.Linq;
using Riddler.Audio;
using Riddler.Cinematics;
using UnityEditor;
using UnityEngine;

namespace Riddler.EditorTools
{
    /// <summary>
    /// Creates and keeps up to date Assets/_Project/Resources/AudioLibrary.asset: a slot for every
    /// music track, sound effect, ambience loop and voice line in the game. Drag your own AudioClip
    /// into a slot to replace that sound. Existing assignments are never touched.
    /// </summary>
    public static class AudioLibrarySetup
    {
        public const string AssetPath = "Assets/_Project/Resources/AudioLibrary.asset";

        [MenuItem("The Riddler/Audio Library (replace music, sounds and voices)", priority = 20)]
        public static void Open()
        {
            var lib = Ensure();
            Selection.activeObject = lib;
            EditorGUIUtility.PingObject(lib);
        }

        public static AudioLibrary Ensure()
        {
            var lib = AssetDatabase.LoadAssetAtPath<AudioLibrary>(AssetPath);
            bool created = false;
            if (lib == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(AssetPath));
                lib = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(lib, AssetPath);
                created = true;
            }
            bool changed = created;
            void Fill(System.Collections.Generic.List<AudioLibrary.SoundSlot> list, string[] names)
            {
                foreach (var n in names)
                    if (!list.Any(s => s.name == n)) { list.Add(new AudioLibrary.SoundSlot { name = n }); changed = true; }
            }
            Fill(lib.music, AudioLibrary.MusicNames);
            Fill(lib.effects, AudioLibrary.EffectNames);
            Fill(lib.ambience, AudioLibrary.AmbienceNames);
            foreach (var line in DialogueDatabase.All().OrderBy(l => l.id))
            {
                var slot = lib.voices.FirstOrDefault(v => v.lineId == line.id);
                string label = $"{line.id}   {DialogueDatabase.DisplayName(line.character)}";
                if (slot == null)
                {
                    lib.voices.Add(new AudioLibrary.VoiceSlot { lineId = line.id, name = label, line = line.text });
                    changed = true;
                }
                else if (slot.line != line.text || slot.name != label) { slot.line = line.text; slot.name = label; changed = true; }
            }
            if (changed) { EditorUtility.SetDirty(lib); AssetDatabase.SaveAssets(); }
            return lib;
        }
    }
}
