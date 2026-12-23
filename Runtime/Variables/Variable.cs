using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace JFCartier.Whenever
{
    /// <summary>
    /// Base class for every Variable asset (FloatVariable, IntVariable, BoolVariable, StringVariable).
    /// Drag one of these into a VariableCondition or VariableAction instead of typing a string key.
    /// </summary>
    public abstract class Variable : ScriptableObject
    {
        [SerializeField, HideInInspector] private string m_Id;

        /// <summary>
        /// A stable, auto-generated identifier for this variable. Used as the PlayerPrefs key when
        /// Persistent is enabled. Never typed by hand, so it can't have a typo.
        /// </summary>
        public string Id => m_Id;

        /// <summary>
        /// Raised when the Runtime Value changes - set to a different value, or reset. Nothing polls: an Action
        /// like Set Text uses it to refresh a text only when there is something new to show.
        /// </summary>
        public event Action Changed;

        protected void RaiseChanged() => Changed?.Invoke();

        [Tooltip("If true, this variable's value is saved to disk and reloaded automatically, surviving between play sessions and app restarts. If false (default), it always starts fresh from Initial Value.")]
        public bool Persistent;

        // The Variables now in memory. With "Reload Domain" turned off (Enter Play Mode settings), they stay loaded
        // from one Play session to the next and OnEnable doesn't run again, so they are reset here instead.
        private static readonly HashSet<Variable> s_Loaded = new HashSet<Variable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void StartLoadedVariablesFresh()
        {
            foreach (Variable variable in s_Loaded)
            {
                if (variable != null) variable.StartFresh();
            }
        }

        private void StartFresh()
        {
            ResetRuntimeValue();

            if (Persistent)
            {
                LoadPersisted();
            }
        }

        protected virtual void OnEnable()
        {
            s_Loaded.Add(this);

            if (string.IsNullOrEmpty(m_Id))
            {
                m_Id = Guid.NewGuid().ToString("N");
#if UNITY_EDITOR
                EditorUtility.SetDirty(this);
#endif
            }

            StartFresh();
        }

        protected virtual void OnDisable() => s_Loaded.Remove(this);

        /// <summary>
        /// Resets the runtime value back to the initial value shown in the Inspector. Never touches
        /// PlayerPrefs - call LoadPersisted() separately if a saved value should override it.
        /// </summary>
        public abstract void ResetRuntimeValue();

        /// <summary>
        /// Loads a previously saved value from PlayerPrefs into the runtime value, if one exists.
        /// </summary>
        protected abstract void LoadPersisted();

        /// <summary>
        /// Saves the current runtime value to PlayerPrefs.
        /// </summary>
        protected abstract void SavePersisted();

        /// <summary>
        /// Deletes any saved PlayerPrefs value for this variable and resets the runtime value.
        /// </summary>
        public void ClearPersisted()
        {
            PlayerPrefs.DeleteKey(Id);
            PlayerPrefs.Save();
            ResetRuntimeValue();
        }
    }
}
