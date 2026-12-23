using System.Collections;
using UnityEngine;

namespace JFCartier.Whenever.Samples
{
    /// <summary>
    /// An Action of your own: shakes a Transform for a while, then puts it back where it was - a door that rattles,
    /// a crate that trembles, the camera on an explosion. It is a normal class that derives from
    /// <see cref="ActionBase"/>; nothing in the package knows about it, and it shows up in the Add Action list by itself.
    /// This file is all there is to it.
    /// </summary>
    public sealed class DemoCustomShakeAction : ActionBase
    {
        [Tooltip("What to shake.")]
        public Transform target;

        [Tooltip("How far the target moves away from where it is, in metres. The shake fades out over its Seconds.")]
        public float strength = 0.15f;

        [Tooltip("How long it shakes, in seconds.")]
        public float seconds = 1f;

        private Coroutine m_Shake;
        private Vector3 m_Origin;

        // After Trigger (Set Inactive, Destroy...) waits for this before it acts.
        public override float Duration => seconds;

        public override void Execute()
        {
            if (target == null) return;

            // Hit again while it is still shaking: start over, from the real position and not the shaken one.
            Stop();
            m_Origin = target.localPosition;
            m_Shake = StartCoroutine(Shake());
        }

        // The Exit Actions came while it was still shaking: stop and put the target back.
        public override void CancelExecution() => Stop();

        // The zone was switched off or destroyed in the middle of it.
        private void OnDisable() => Stop();

        private IEnumerator Shake()
        {
            for (float time = 0f; time < seconds; time += Time.deltaTime)
            {
                float fade = 1f - time / seconds;
                target.localPosition = m_Origin + Random.insideUnitSphere * (strength * fade);
                yield return null;
            }

            Stop();
        }

        private void Stop()
        {
            if (m_Shake == null) return;

            StopCoroutine(m_Shake);
            m_Shake = null;
            if (target != null) target.localPosition = m_Origin;
        }

        public override bool TryGetValidationWarning(out string message)
        {
            if (target == null)
            {
                message = "Target is empty - there is nothing to shake.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
