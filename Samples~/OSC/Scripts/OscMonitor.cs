using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>Writes the OSC messages arriving on a port into a TextMesh - to see what a board or TouchDesigner sends.</summary>
    [RequireComponent(typeof(TextMesh))]
    public sealed class OscMonitor : MonoBehaviour
    {
        [Tooltip("The UDP port to show.")]
        public int port = 9001;

        [Tooltip("How many messages stay on screen.")]
        public int lines = 6;

        private readonly List<string> m_Shown = new List<string>();
        private OscListener m_Listener;
        private TextMesh m_Text;
        private long m_Seen;

        /// <summary>The text on screen.</summary>
        public string Text => m_Text != null ? m_Text.text : "";

        private void OnEnable()
        {
            m_Text = GetComponent<TextMesh>();
            m_Listener = OscListener.Acquire(port);
            m_Seen = m_Listener.Serial;
            m_Shown.Clear();
            Refresh();
        }

        private void OnDisable()
        {
            m_Listener?.Release();
            m_Listener = null;
        }

        private void Update()
        {
            m_Listener.Poll();

            bool changed = false;
            foreach (OscMessage message in m_Listener.History)
            {
                if (message.Serial <= m_Seen) continue;

                m_Shown.Add(message.ToString());
                changed = true;
            }

            m_Seen = m_Listener.Serial;
            if (changed) Refresh();
        }

        private void Refresh()
        {
            if (m_Shown.Count > lines) m_Shown.RemoveRange(0, m_Shown.Count - lines);

            var text = new StringBuilder();
            text.Append(m_Listener.Error ?? $"Listening on UDP port {port}").Append('\n');
            if (m_Shown.Count == 0) text.Append("(nothing received yet)");
            foreach (string line in m_Shown) text.Append(line).Append('\n');
            m_Text.text = text.ToString().TrimEnd('\n');
        }
    }
}
