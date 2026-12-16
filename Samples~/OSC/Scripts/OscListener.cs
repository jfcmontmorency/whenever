using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>
    /// Listens on one UDP port for OSC messages and remembers the latest ones. Everything runs on Unity's main
    /// thread: <see cref="Poll"/> reads what has arrived since the last call, so there is no thread to manage.
    /// Several Conditions (or an <see cref="OscMonitor"/>) on the same port share one listener - get it with
    /// <see cref="Acquire"/> and give it back with <see cref="Release"/>.
    /// </summary>
    public sealed class OscListener
    {
        private const int HistorySize = 256;

        private static readonly Dictionary<int, OscListener> s_Listeners = new Dictionary<int, OscListener>();

        private readonly Socket m_Socket;
        private readonly byte[] m_Buffer = new byte[65536];
        private readonly List<OscMessage> m_Decoded = new List<OscMessage>();
        private readonly List<OscMessage> m_History = new List<OscMessage>();
        private int m_Users;

        public int Port { get; }

        /// <summary>Why the port can't be listened to (usually: another program already uses it). Null when all is well.</summary>
        public string Error { get; }

        /// <summary>How many messages have been received so far.</summary>
        public long Serial { get; private set; }

        /// <summary>The most recent messages, oldest first (the last 256).</summary>
        public IReadOnlyList<OscMessage> History => m_History;

        public static OscListener Acquire(int port)
        {
            if (!s_Listeners.TryGetValue(port, out OscListener listener))
            {
                listener = new OscListener(port);
                s_Listeners[port] = listener;
            }

            listener.m_Users++;
            return listener;
        }

        /// <summary>Gives the listener back. The port is closed when nobody uses it any more.</summary>
        public void Release()
        {
            if (--m_Users > 0) return;

            s_Listeners.Remove(Port);
            m_Socket?.Close();
        }

        private OscListener(int port)
        {
            Port = port;
            try
            {
                m_Socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                m_Socket.Bind(new IPEndPoint(IPAddress.Any, port));
                m_Socket.Blocking = false;
            }
            catch (Exception e) when (e is SocketException || e is ArgumentOutOfRangeException)
            {
                Error = e is SocketException s && s.SocketErrorCode == SocketError.AddressAlreadyInUse
                    ? $"UDP port {port} is already used by another program."
                    : $"Can't listen on UDP port {port}: {e.Message}";
                Debug.LogWarning("[OSC] " + Error);
                m_Socket?.Close();
                m_Socket = null;
            }
        }

        /// <summary>Reads every datagram that has arrived since the last call. Cheap when nothing has.</summary>
        public void Poll()
        {
            if (m_Socket == null) return;

            try
            {
                while (m_Socket.Available > 0)
                {
                    EndPoint from = new IPEndPoint(IPAddress.Any, 0);
                    int length = m_Socket.ReceiveFrom(m_Buffer, ref from);

                    m_Decoded.Clear();
                    OscCodec.Decode(m_Buffer, length, m_Decoded);
                    foreach (OscMessage message in m_Decoded)
                    {
                        message.Serial = ++Serial;
                        m_History.Add(message);
                    }
                }
            }
            catch (SocketException)
            {
                // An ICMP "port unreachable" from an earlier send can surface here; nothing to do about it.
            }

            if (m_History.Count > HistorySize) m_History.RemoveRange(0, m_History.Count - HistorySize);
        }
    }
}
