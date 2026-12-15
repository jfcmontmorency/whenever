using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Takes physics out of the way while Transform Actions move an object - a Rigidbody made kinematic, a
    /// Rigidbody2D switched to Kinematic, a CharacterController disabled - and puts it back afterwards.
    ///
    /// Shared by every Transform Action, with a count per component: when two of them move the same object at
    /// once, the first one remembers how it was, the others only add to the count, and it's put back only when
    /// the last one is done. With each Action remembering on its own, the second one would remember the state
    /// the first one had set (already kinematic) and put that back at the end - leaving the object kinematic
    /// for good - or the first one would restore it while the second was still moving it.
    /// </summary>
    internal static class PhysicsSuspension
    {
        private struct Entry<T>
        {
            public int Count;
            public T Original;
        }

        private static readonly Dictionary<Rigidbody, Entry<bool>> s_Rigidbodies = new Dictionary<Rigidbody, Entry<bool>>();
        private static readonly Dictionary<Rigidbody2D, Entry<RigidbodyType2D>> s_Rigidbodies2D = new Dictionary<Rigidbody2D, Entry<RigidbodyType2D>>();
        private static readonly Dictionary<CharacterController, int> s_Controllers = new Dictionary<CharacterController, int>();

        // With domain reload turned off in Enter Play Mode settings, statics survive from one play session to
        // the next - start each one empty.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_Rigidbodies.Clear();
            s_Rigidbodies2D.Clear();
            s_Controllers.Clear();
        }

        public static void Suspend(Rigidbody rb)
        {
            if (s_Rigidbodies.TryGetValue(rb, out Entry<bool> entry)) entry.Count++;
            else entry = new Entry<bool> { Count = 1, Original = rb.isKinematic };

            s_Rigidbodies[rb] = entry;
            rb.isKinematic = true;
        }

        public static void Restore(Rigidbody rb)
        {
            if (!Release(s_Rigidbodies, rb, out Entry<bool> entry)) return;
            if (rb != null) rb.isKinematic = entry.Original;
        }

        public static void Suspend(Rigidbody2D rb)
        {
            if (s_Rigidbodies2D.TryGetValue(rb, out Entry<RigidbodyType2D> entry)) entry.Count++;
            else entry = new Entry<RigidbodyType2D> { Count = 1, Original = rb.bodyType };

            s_Rigidbodies2D[rb] = entry;
            rb.bodyType = RigidbodyType2D.Kinematic;

            // Unlike a 3D Rigidbody, a Kinematic 2D one keeps its velocity and carries on with it by itself. Take
            // it away, so the move is the only thing moving the body and it falls again from rest afterwards.
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        public static void Restore(Rigidbody2D rb)
        {
            if (!Release(s_Rigidbodies2D, rb, out Entry<RigidbodyType2D> entry)) return;
            if (rb != null) rb.bodyType = entry.Original;
        }

        /// <summary>
        /// Returns false, and leaves it alone, when the controller was already disabled by something else - it
        /// isn't ours to turn back on. Call Restore only after a true.
        /// </summary>
        public static bool Suspend(CharacterController controller)
        {
            if (s_Controllers.TryGetValue(controller, out int count))
            {
                s_Controllers[controller] = count + 1;
                return true;
            }

            if (!controller.enabled) return false;

            s_Controllers[controller] = 1;
            controller.enabled = false;
            return true;
        }

        public static void Restore(CharacterController controller)
        {
            if (ReferenceEquals(controller, null)) return;
            if (!s_Controllers.TryGetValue(controller, out int count)) return;

            if (count > 1)
            {
                s_Controllers[controller] = count - 1;
                return;
            }

            s_Controllers.Remove(controller);
            if (controller != null) controller.enabled = true;
        }

        // Counts one user down. True when that was the last one - the entry is removed and returned, to be put
        // back. A component destroyed meanwhile still finds its entry (looked up by instance id), so it's
        // cleaned up rather than left behind.
        private static bool Release<TKey, T>(Dictionary<TKey, Entry<T>> entries, TKey key, out Entry<T> entry)
            where TKey : Object
        {
            if (ReferenceEquals(key, null) || !entries.TryGetValue(key, out entry))
            {
                entry = default;
                return false;
            }

            if (entry.Count > 1)
            {
                entry.Count--;
                entries[key] = entry;
                return false;
            }

            entries.Remove(key);
            return true;
        }
    }
}
