using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Sends an OSC message over the network - to TouchDesigner, Max, Pure Data, Ableton, an Arduino or ESP32
    /// with an OSC library, or to another Unity project. Written outside the Whenever package, as an example of
    /// an Action of your own: it only derives from <see cref="ActionBase"/>, and this file is all there is to it.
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

        private Socket m_Socket;
        private bool m_Warned;

        public override void Execute()
        {
            try
            {
                m_Socket ??= new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                m_Socket.SendTo(Message(), new IPEndPoint(Resolve(host), port));
            }
            catch (Exception e) when (e is SocketException || e is ArgumentException)
            {
                if (m_Warned) return;
                m_Warned = true;
                Debug.LogWarning($"[OSC] Can't send to {host}:{port}: {e.Message}", this);
            }
        }

        private void OnDestroy() => m_Socket?.Close();

        // An OSC message: the address, then the type of the value (",f" for a float...), then the value.
        // Every piece is made of whole 4-byte words, numbers are big endian, and text ends with zeros.
        private byte[] Message()
        {
            var bytes = new List<byte>();
            Zeros(bytes, address);
            switch (valueType)
            {
                case ValueType.Float: Zeros(bytes, ",f"); Number(bytes, BitConverter.GetBytes(floatValue)); break;
                case ValueType.Int: Zeros(bytes, ",i"); Number(bytes, BitConverter.GetBytes(intValue)); break;
                case ValueType.Bool: Zeros(bytes, boolValue ? ",T" : ",F"); break;
                case ValueType.Text: Zeros(bytes, ",s"); Zeros(bytes, textValue ?? ""); break;
                default: Zeros(bytes, ","); break;
            }

            return bytes.ToArray();
        }

        private static void Zeros(List<byte> bytes, string text)
        {
            bytes.AddRange(Encoding.UTF8.GetBytes(text));
            do bytes.Add(0); while (bytes.Count % 4 != 0);
        }

        private static void Number(List<byte> bytes, byte[] littleEndian)
        {
            if (BitConverter.IsLittleEndian) Array.Reverse(littleEndian);
            bytes.AddRange(littleEndian);
        }

        // An address ("192.168.1.20") is used as it is; a name ("touch.local") is looked up.
        private static IPAddress Resolve(string name)
        {
            if (IPAddress.TryParse(name, out IPAddress ip)) return ip;

            foreach (IPAddress candidate in Dns.GetHostAddresses(name))
            {
                if (candidate.AddressFamily == AddressFamily.InterNetwork) return candidate;
            }

            throw new ArgumentException($"No IPv4 address for \"{name}\".");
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
