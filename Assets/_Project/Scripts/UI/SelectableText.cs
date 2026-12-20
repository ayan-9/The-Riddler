using System;
using UnityEngine;
using UnityEngine.UI;

namespace Riddler.UI
{
    /// <summary>
    /// Makes a scroll-view Text selectable with the mouse (drag, double-click a word) and copyable with Ctrl+C,
    /// using a read-only InputField on the same object. The mouse wheel still scrolls the parent ScrollRect.
    /// Remembers the last highlight, because Unity clears an InputField's selection as soon as a button is clicked.
    /// </summary>
    public class SelectableText : MonoBehaviour
    {
        ReadOnlyTextField field;
        string selected;
        public Action onChanged;

        /// <summary>The highlighted text, or null when nothing is highlighted.</summary>
        public string Selected => selected;

        public static SelectableText Attach(Text text)
        {
            var go = text.gameObject;
            string content = text.text;
            text.supportRichText = false;      // InputField needs plain text (evidence is already escaped)
            text.raycastTarget = true;         // the field needs a graphic to receive clicks
            var f = go.AddComponent<ReadOnlyTextField>();
            f.textComponent = text;
            f.lineType = InputField.LineType.MultiLineNewline;
            f.readOnly = true;
            f.characterLimit = 0;
            f.caretWidth = 1;
            f.caretColor = new Color(0, 0, 0, 0);
            f.customCaretColor = true;
            f.selectionColor = new Color(0.3f, 0.75f, 0.4f, 0.45f);
            f.transition = Selectable.Transition.None;
            f.navigation = new Navigation { mode = Navigation.Mode.None };
            f.text = content;
            var s = go.AddComponent<SelectableText>();
            s.field = f;
            return s;
        }

        void Update()
        {
            if (!field || !field.isFocused) return;
            int a = Mathf.Clamp(field.selectionAnchorPosition, 0, field.text.Length);
            int b = Mathf.Clamp(field.selectionFocusPosition, 0, field.text.Length);
            string now = a == b ? null : field.text.Substring(Mathf.Min(a, b), Mathf.Abs(a - b));
            if (now != null && now.Trim().Length == 0) now = null;
            // a plain click inside the text (no drag) clears the highlight; clicking a button elsewhere keeps it
            if (now != selected) { selected = now; onChanged?.Invoke(); }
        }

        /// <summary>Test hook: highlight a range as if the player had dragged over it.</summary>
        public void SelectForTest(int start, int length)
        {
            selected = field.text.Substring(start, length);
            onChanged?.Invoke();
        }
    }
}
