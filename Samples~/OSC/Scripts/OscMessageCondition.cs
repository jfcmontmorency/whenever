using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Met when an OSC message with a given address has arrived and its value passes the comparison - a button
    /// on an Arduino, a slider in TouchDesigner. It listens on a UDP port. Written outside the Whenever package,
    /// as an example of a Condition of your own: it only derives from <see cref="ConditionBase"/>, and this file
    /// is all there is to it.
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

        [Tooltip("Writes every message that arrives on the port in the Console - to see what a board or TouchDesigner sends.")]
        public bool logMessages;

        // A port can only be listened to once, so every Condition on the same port shares one socket.
        private sealed class Port
        {
            public Socket socket;
            public string error;
            public readonly List<OscMessageCondition> listeners = new List<OscMessageCondition>();
        }

        private static readonly Dictionary<int, Port> s_Ports = new Dictionary<int, Port>();
        private static readonly byte[] s_Buffer = new byte[65536];

        private Port m_Port;
        private bool m_Met;    // the last value that arrived passes
        private bool m_Passed; // one passed since the last check, even if the value has changed again since

        public override void OnAwake() => Open();

        private void OnDestroy()
        {
            if (m_Port == null) return;

            m_Port.listeners.Remove(this);
            if (m_Port.listeners.Count == 0)
            {
                m_Port.socket?.Close();
                s_Ports.Remove(port);
            }

            m_Port = null;
        }

        private void Open()
        {
            if (m_Port != null || port < 1 || port > 65535) return;

            if (!s_Ports.TryGetValue(port, out m_Port))
            {
                m_Port = new Port();
                s_Ports[port] = m_Port;
                try
                {
                    m_Port.socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                    m_Port.socket.Bind(new IPEndPoint(IPAddress.Any, port));
                    m_Port.socket.Blocking = false;
                }
                catch (SocketException e)
                {
                    m_Port.socket?.Close();
                    m_Port.socket = null;
                    m_Port.error = e.SocketErrorCode == SocketError.AddressAlreadyInUse
                        ? $"UDP port {port} is already used by another program."
                        : $"Can't listen on UDP port {port}: {e.Message}";
                    Debug.LogWarning("[OSC] " + m_Port.error, this);
                }
            }

            m_Port.listeners.Add(this);
        }

        public override bool Evaluate()
        {
            Open();
            if (m_Port?.socket == null) return false;

            try
            {
                // Read whatever has arrived since the last check.
                while (m_Port.socket.Available > 0)
                {
                    EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    int length = m_Port.socket.ReceiveFrom(s_Buffer, ref from);
                    try { Read(m_Port, 0, length); }
                    catch (FormatException) { } // not OSC, or cut short: ignored
                }
            }
            catch (SocketException) { }

            // A button that went 1 then 0 inside one frame is over by now, but the press still counts once.
            bool met = m_Met || m_Passed;
            m_Passed = false;
            return met;
        }

        // A datagram is one message, or a bundle of them (#bundle, a time tag, then size + content for each).
        private static void Read(Port port, int start, int end)
        {
            int at = start;
            string first = ReadText(ref at, end);

            if (first == "#bundle")
            {
                at += 8; // the time tag
                while (at + 4 <= end)
                {
                    int size = ReadInt(ref at, end);
                    if (size < 0 || at + size > end) throw new FormatException();
                    Read(port, at, at + size);
                    at += size;
                }

                return;
            }

            if (first.Length == 0 || first[0] != '/') throw new FormatException();

            // Only the first value matters: its type tag is a letter after the comma, then the value follows.
            string tags = at < end ? ReadText(ref at, end) : ",";
            char type = tags.Length > 1 ? tags[1] : ' ';
            float value;
            switch (type)
            {
                case ' ': value = 1f; break; // no value at all: a bang
                case 'T': value = 1f; break;
                case 'F': value = 0f; break;
                case 'i': value = ReadInt(ref at, end); break;
                case 'f': value = BitConverter.Int32BitsToSingle(ReadInt(ref at, end)); break;
                default: Deliver(port, first, null); return; // text and the rest are not numbers
            }

            Deliver(port, first, value);
        }

        private static void Deliver(Port port, string address, float? value)
        {
            if (port.listeners.Exists(l => l.logMessages)) Debug.Log($"[OSC] {address} {(value.HasValue ? value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "(not a number)")}");
            if (!value.HasValue) return;

            foreach (OscMessageCondition listener in port.listeners)
            {
                if (listener.address != address) continue;

                listener.m_Met = ComparisonUtility.Compare(value.Value, listener.threshold, listener.operatorValue);
                listener.m_Passed |= listener.m_Met;
            }
        }

        private static int ReadInt(ref int at, int end)
        {
            if (at + 4 > end) throw new FormatException();
            int value = (s_Buffer[at] << 24) | (s_Buffer[at + 1] << 16) | (s_Buffer[at + 2] << 8) | s_Buffer[at + 3];
            at += 4;
            return value;
        }

        // Text ends with a zero, then zeros up to a multiple of 4 bytes.
        private static string ReadText(ref int at, int end)
        {
            int stop = at;
            while (stop < end && s_Buffer[stop] != 0) stop++;
            if (stop >= end) throw new FormatException();

            string text = Encoding.UTF8.GetString(s_Buffer, at, stop - at);
            at += (stop - at) / 4 * 4 + 4;
            if (at > end) throw new FormatException();
            return text;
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

            message = m_Port?.error;
            return message != null;
        }
    }
}
