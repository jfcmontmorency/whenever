using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Met when an OSC message with a given address has arrived and its value passes the comparison - a button
    /// on an Arduino, a slider in TouchDesigner. It listens on a UDP port. Written outside the Whenever package,
    /// as an example of a Condition of your own: it only derives from <see cref="ConditionBase"/>.
    /// </summary>
    public sealed class OscMessageCondition : ConditionBase
    {
        [Tooltip("The UDP port to listen on - the one the sender is set to send to.")]
        public int port = 9001;

        [Tooltip("The address of the messages to look at, starting with a slash - for example /whenever/button. Case matters.")]
        public string address = "/whenever/button";

        [Tooltip("How the message's value is compared with Threshold. A message with no value counts as 1; true counts as 1 and false as 0.")]
        public ComparisonOperator operatorValue = ComparisonOperator.GreaterThan;

        public float threshold = 0.5f;

        private OscListener m_Listener;
        private long m_Seen;
        private bool m_Met;

        public override void OnAwake() => Open();

        private void OnDestroy()
        {
            m_Listener?.Release();
            m_Listener = null;
        }

        private void Open()
        {
            if (m_Listener != null || port < 1 || port > 65535) return;

            m_Listener = OscListener.Acquire(port);
            m_Seen = m_Listener.Serial;
        }

        public override bool Evaluate()
        {
            Open();
            if (m_Listener == null) return false;

            m_Listener.Poll();

            // Messages that came in since the last check, oldest first. The value of the last matching one is what
            // "the value is now" - but if a button went 1 then 0 inside one frame, the 1 still counts once.
            bool passedSinceLastCheck = false;
            foreach (OscMessage message in m_Listener.History)
            {
                if (message.Serial <= m_Seen || message.Address != address || !message.TryGetNumber(out float value)) continue;

                m_Met = ComparisonUtility.Compare(value, threshold, operatorValue);
                passedSinceLastCheck |= m_Met;
            }

            m_Seen = m_Listener.Serial;
            return passedSinceLastCheck || m_Met;
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (port < 1 || port > 65535)
            {
                message = "Port must be between 1 and 65535.";
                return true;
            }

            if (string.IsNullOrEmpty(address) || address[0] != '/')
            {
                message = "Address must start with a slash, like /whenever/button.";
                return true;
            }

            if (m_Listener != null && m_Listener.Error != null)
            {
                message = m_Listener.Error;
                return true;
            }

            message = null;
            return false;
        }
    }
}
