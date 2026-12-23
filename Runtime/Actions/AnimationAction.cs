using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Plays a clip on an Animator, drives one of its Controller's parameters (Trigger, Bool, Int, Float),
    /// or stops it.
    /// </summary>
    public sealed class AnimationAction : ActionBase
    {
        public enum AnimationEffect
        {
            [InspectorName("Set Trigger")] SetTrigger,
            [InspectorName("Set Bool")] SetBool,
            [InspectorName("Set Int")] SetInt,
            [InspectorName("Set Float")] SetFloat,
            [InspectorName("Play Clip")] PlayClip,
            Stop,
        }

        public TargetMode targetMode = TargetMode.SpecificObject;

        [Tooltip("The Animator to control. Used when Target Mode is Specific Object.")]
        public Animator target;

        [Tooltip("Set Trigger/Bool/Int/Float drive a parameter of the Animator Controller (it needs a transition that " +
                 "uses it). Play Clip plays one clip directly, without going through the Controller. Stop stops the Animator.")]
        public AnimationEffect effect = AnimationEffect.SetTrigger;

        [Tooltip("Plays this clip directly, regardless of what's set up in the Animator Controller. It stays on its last " +
                 "pose; the Controller is handed back when something else (a Trigger, Stop, Exit Actions) takes over.")]
        public AnimationClip clipToPlay;

        [FormerlySerializedAs("triggerName")]
        [Tooltip("The name of the parameter in the Animator Controller. Its type must match the Effect.")]
        public string parameterName;

        [Tooltip("The value to give the Bool parameter.")]
        public bool boolValue = true;

        [Tooltip("The value to give the Int parameter.")]
        public int intValue;

        [Tooltip("The value to give the Float parameter.")]
        public float floatValue;

        // Before Effect existed this was the "Stop Animation" checkbox: -1 on anything saved since, 0 or 1 on older
        // data, which OnAfterDeserialize turns into an Effect.
        [SerializeField, HideInInspector, FormerlySerializedAs("stopAnimation")]
        private int m_LegacyStop = -1;

        public override bool RequiresCollisionObjectData => targetMode == TargetMode.EnteringObjects;

        private PlayableGraph m_Graph;
        private Animator m_ControllerOwner;
        private RuntimeAnimatorController m_SavedController;

        public override void Execute()
        {
            Apply(target);
        }

        public override void Execute(GameObject collidingObject)
        {
            Apply(collidingObject != null ? collidingObject.GetComponent<Animator>() : null);
        }

        public override void CancelExecution()
        {
            DestroyGraph();
        }

        // Old data is converted on the main thread, not while a scene deserializes (the Clip To Play reference is
        // not resolved yet then): OnValidate when it loads in the editor, and Apply() at run time.
        private void OnValidate()
        {
            MigrateLegacy();
        }

        /// <summary>
        /// Old data had a "Stop Animation" checkbox, a Clip To Play and a Trigger Name, with the clip winning over
        /// the trigger: turn it into an Effect. Does nothing on anything saved since.
        /// </summary>
        private void MigrateLegacy()
        {
            if (m_LegacyStop < 0) return;

            if (m_LegacyStop == 1) effect = AnimationEffect.Stop;
            else if (clipToPlay != null) effect = AnimationEffect.PlayClip;
            else effect = AnimationEffect.SetTrigger;
            m_LegacyStop = -1;
        }

        private void Apply(Animator animator)
        {
            MigrateLegacy();
            if (animator == null) return;

            if (effect == AnimationEffect.Stop)
            {
                DestroyGraph();
                animator.enabled = false;
                return;
            }

            animator.enabled = true;

            if (effect == AnimationEffect.PlayClip)
            {
                if (clipToPlay != null) PlayClipDirectly(animator, clipToPlay);
                return;
            }

            if (string.IsNullOrEmpty(parameterName)) return;

            // Parameters belong to the Controller: hand it back if a clip had taken the Animator over.
            DestroyGraph();

            switch (effect)
            {
                case AnimationEffect.SetTrigger: animator.SetTrigger(parameterName); break;
                case AnimationEffect.SetBool: animator.SetBool(parameterName, boolValue); break;
                case AnimationEffect.SetInt: animator.SetInteger(parameterName, intValue); break;
                case AnimationEffect.SetFloat: animator.SetFloat(parameterName, floatValue); break;
            }
        }

        // Animator.Play(string) looks up a *state* in the Animator Controller by name, which only works
        // if that state happens to be named exactly like the clip - easy to break and fails silently.
        // Playing through a PlayableGraph instead plays the clip itself, with no naming requirement.
        private void PlayClipDirectly(Animator animator, AnimationClip clip)
        {
            DestroyGraph();

            // If a Controller is still assigned, Unity keeps driving the Animator with it in parallel
            // with our graph, so both end up visibly blending together. Detach it while our clip plays,
            // and hand it back in DestroyGraph() once we're done (Stop, a Trigger, or getting interrupted).
            m_ControllerOwner = animator;
            m_SavedController = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = null;

            m_Graph = PlayableGraph.Create(name + " (Animation Action)");
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(m_Graph, "Output", animator);
            AnimationClipPlayable clipPlayable = AnimationClipPlayable.Create(m_Graph, clip);
            output.SetSourcePlayable(clipPlayable);
            m_Graph.Play();
        }

        private void DestroyGraph()
        {
            if (m_Graph.IsValid())
            {
                m_Graph.Destroy();
            }

            if (m_ControllerOwner != null)
            {
                m_ControllerOwner.runtimeAnimatorController = m_SavedController;
                m_ControllerOwner = null;
                m_SavedController = null;
            }
        }

        private void OnDisable()
        {
            DestroyGraph();
        }

        public override bool TryGetValidationWarning(out string message)
        {
            MigrateLegacy();

            if (targetMode == TargetMode.SpecificObject && target == null)
            {
                message = "Target is empty - there's no Animator to control.";
                return true;
            }

            if (effect == AnimationEffect.PlayClip && clipToPlay == null)
            {
                message = "Nothing to do - set Clip To Play.";
                return true;
            }

            if (effect != AnimationEffect.PlayClip && effect != AnimationEffect.Stop && string.IsNullOrEmpty(parameterName))
            {
                message = "Nothing to do - set the Parameter Name.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
