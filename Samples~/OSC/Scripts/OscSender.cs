using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace JFCartier.Whenever.Osc
{
    /// <summary>Sends OSC messages over UDP. One socket serves every <see cref="OscSendAction"/>.</summary>
    public static class OscSender
    {
        private static readonly Dictionary<string, IPEndPoint> s_Targets = new Dictionary<string, IPEndPoint>();
        private static readonly HashSet<string> s_Warned = new HashSet<string>();
        private static Socket s_Socket;

        /// <summary>Sends a message. Returns false (after a warning in the Console, once per target) when it can't be sent.</summary>
        public static bool Send(string host, int port, OscMessage message)
        {
            string key = host + ":" + port;
            try
            {
                if (!s_Targets.TryGetValue(key, out IPEndPoint target))
                {
                    target = new IPEndPoint(Resolve(host), port);
                    s_Targets[key] = target;
                }

                s_Socket ??= new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                byte[] bytes = OscCodec.Encode(message);
                s_Socket.SendTo(bytes, target);
                return true;
            }
            catch (Exception e) when (e is SocketException || e is ArgumentException)
            {
                if (s_Warned.Add(key)) Debug.LogWarning($"[OSC] Can't send to {key}: {e.Message}");
                return false;
            }
        }

        // An address ("192.168.1.20") is used as it is; a name ("touch.local") is looked up once.
        private static IPAddress Resolve(string host)
        {
            if (IPAddress.TryParse(host, out IPAddress address)) return address;

            foreach (IPAddress candidate in Dns.GetHostAddresses(host))
            {
                if (candidate.AddressFamily == AddressFamily.InterNetwork) return candidate;
            }

            throw new ArgumentException($"No IPv4 address for \"{host}\".");
        }

        // The Editor can keep static fields between two Play sessions (Enter Play Mode without a domain reload).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            s_Socket?.Close();
            s_Socket = null;
            s_Targets.Clear();
            s_Warned.Clear();
        }
    }
}
