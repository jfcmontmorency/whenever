using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Writes a text on a TextMesh Pro, UI Text or TextMesh object. The text can show Variables: write {0}, {1}...
    /// where their values go ("Coins: {0}/{1}") and list the Variables in that order. With Keep Updated, the text
    /// then follows the Variables - a score, a number of coins, an ammo count - without any script.
    /// </summary>
    public sealed class SetTextAction : ActionBase
    {
        [Tooltip("The object that has the text: a TextMesh Pro text (UI or 3D), a UI Text, or a TextMesh.")]
        public GameObject target;

        [TextArea(1, 4)]
        [Tooltip("The text to write. {0}, {1}... are replaced by the value of the Variables below, in the order of the list - for example \"Coins: {0}/{1}\". With no {} it is written as it is.")]
        public string text = "";

        [Tooltip("The Variables whose values go in the text: the first one at {0}, the second at {1}...")]
        public List<Variable> variables = new List<Variable>();

        [Tooltip("After the Action has run once, the text keeps following the Variables: it is written again each time one of them changes. It goes on until this object is switched off. Turn it off for a message that is written once.")]
        public bool keepUpdated = true;

        private static readonly Regex s_Placeholder = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        private bool m_Following;

        public override void Execute()
        {
            Refresh();

            if (keepUpdated && !m_Following)
            {
                foreach (Variable variable in variables)
                {
                    if (variable != null) variable.Changed += Refresh;
                }

                m_Following = true;
            }
        }

        private void OnDisable() => StopFollowing();

        private void OnDestroy() => StopFollowing();

        private void StopFollowing()
        {
            if (!m_Following) return;

            foreach (Variable variable in variables)
            {
                if (variable != null) variable.Changed -= Refresh;
            }

            m_Following = false;
        }

        /// <summary>The text as it is written now, with the Variables' values in place.</summary>
        public string Compose()
        {
            return s_Placeholder.Replace(text ?? string.Empty, match =>
            {
                // A {number} with no Variable behind it is left as it is, so a typo is visible on screen.
                int index = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                return index < variables.Count && variables[index] != null ? ValueOf(variables[index]) : match.Value;
            });
        }

        private static string ValueOf(Variable variable)
        {
            switch (variable)
            {
                case FloatVariable f: return f.RuntimeValue.ToString("0.##", CultureInfo.InvariantCulture);
                case IntVariable i: return i.RuntimeValue.ToString(CultureInfo.InvariantCulture);
                case BoolVariable b: return b.RuntimeValue ? "true" : "false";
                case StringVariable s: return s.RuntimeValue ?? string.Empty;
                default: return string.Empty;
            }
        }

        private void Refresh()
        {
            if (target == null) return;

            string composed = Compose();
            if (target.TryGetComponent(out TMP_Text tmp)) tmp.text = composed;
            else if (target.TryGetComponent(out Text ui)) ui.text = composed;
            else if (target.TryGetComponent(out TextMesh mesh)) mesh.text = composed;
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (target == null)
            {
                message = "Target is empty - pick the object that has the text.";
                return true;
            }

            if (!target.TryGetComponent(out TMP_Text _) && !target.TryGetComponent(out Text _) && !target.TryGetComponent(out TextMesh _))
            {
                message = "Target has no text: it needs a TextMesh Pro text, a UI Text or a TextMesh.";
                return true;
            }

            var shown = new StringBuilder();
            foreach (Match match in s_Placeholder.Matches(text ?? string.Empty))
            {
                int index = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
                if (index >= variables.Count || variables[index] == null) shown.Append(match.Value).Append(' ');
            }

            if (shown.Length > 0)
            {
                message = $"{shown.ToString().TrimEnd()} in the text has no Variable: add one to the list, in that position.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
