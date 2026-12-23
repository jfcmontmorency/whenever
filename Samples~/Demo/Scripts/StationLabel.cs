using TMPro;
using UnityEngine;

namespace JFCartier.Whenever.Samples
{
    /// <summary>
    /// The sign above a Demo station: a small coloured tag naming the concept (Action, Condition, ...)
    /// followed by the title. Both live in one TextMeshPro text, so the tag always stays above the title,
    /// however many lines the title needs. Fill in Tag and Title here; the text is written for you.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class StationLabel : MonoBehaviour
    {
        /// <summary>The concepts of the package, one colour each.</summary>
        public enum Concept
        {
            None,
            Collider,
            Action,
            Condition,
            Option,
            Variable,
            Watcher,
        }

        [Tooltip("The concept this station is about. It sets the tag above the title and its colour.")]
        public new Concept tag = Concept.None; // "new": it hides Component.tag, which a sign has no use for here

        [Tooltip("The station's name, shown under the tag. It wraps on two lines if it needs to.")]
        public string title = "";

        /// <summary>The colour of each concept's tag. Change them here to recolour every sign at once.</summary>
        public static Color ColorOf(Concept concept)
        {
            switch (concept)
            {
                case Concept.Collider: return new Color32(0xFF, 0x6B, 0x6B, 0xFF);
                case Concept.Action: return new Color32(0x80, 0xFF, 0x90, 0xFF);
                case Concept.Condition: return new Color32(0x26, 0x90, 0xDB, 0xFF);
                case Concept.Option: return new Color32(0x91, 0x63, 0xFD, 0xFF);
                case Concept.Variable: return new Color32(0xF8, 0x6B, 0x5F, 0xFF);
                case Concept.Watcher: return new Color32(0xFF, 0xD1, 0x66, 0xFF);
                default: return Color.white;
            }
        }

        /// <summary>Writes the tag and title into the TextMeshPro text.</summary>
        public void Apply()
        {
            var text = GetComponent<TMP_Text>();
            if (text == null) return;

            // Nothing filled in yet: leave whatever text is already there.
            if (tag == Concept.None && string.IsNullOrEmpty(title)) return;

            string composed = title;
            if (tag != Concept.None)
            {
                string hex = ColorUtility.ToHtmlStringRGB(ColorOf(tag));
                composed = "<size=40%><color=#" + hex + "><cspace=0.1em><allcaps>" + tag + "</allcaps></cspace></color></size>\n" + title;
            }

            if (text.text == composed) return;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RecordObject(text, "Update station label");
#endif
            text.text = composed;
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(text);
#endif
        }

        private void OnValidate()
        {
            Apply();
        }
    }
}
