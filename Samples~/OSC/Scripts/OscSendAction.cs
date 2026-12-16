using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Sends an OSC message over the network - to TouchDesigner, Max, Pure Data, Ableton, an Arduino or ESP32
    /// with an OSC library, or to another Unity project. Written outside the Whenever package, as an example of
    /// an Action of your own: it only derives from <see cref="ActionBase"/>.
    /// </summary>
    public sealed class OscSendAction : ActionBase
    {
        public enum ValueType
        {
            None,
            Float,
            Int,
            Bool,
            Text,
        }

        [Tooltip("The computer or board to send to: an IP address (192.168.1.20) or a name. 127.0.0.1 is this computer.")]
        public string host = "127.0.0.1";

        [Tooltip("The UDP port the receiver listens on (in TouchDesigner: the OSC In port).")]
        public int port = 9001;

        [Tooltip("What the message is about, starting with a slash - for example /whenever/button.")]
        public string address = "/whenever/button";

        [Tooltip("The value sent with the message. None sends the address alone (a \"bang\").")]
        public ValueType valueType = ValueType.Float;

        public float floatValue = 1f;
        public int intValue = 1;
        public bool boolValue = true;
        public string textValue = "";

        public override void Execute()
        {
            OscSender.Send(host, port, new OscMessage(address, Value()));
        }

        private object[] Value()
        {
            switch (valueType)
            {
                case ValueType.Float: return new object[] { floatValue };
                case ValueType.Int: return new object[] { intValue };
                case ValueType.Bool: return new object[] { boolValue };
                case ValueType.Text: return new object[] { textValue ?? "" };
                default: return new object[0];
            }
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (string.IsNullOrWhiteSpace(host))
            {
                message = "Host is empty - say which computer to send to (127.0.0.1 is this one).";
                return true;
            }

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

            message = null;
            return false;
        }
    }
}
