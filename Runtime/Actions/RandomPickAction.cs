using System;
using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Turns on one object of a list, chosen at random, and turns the others off. Give each object what it
    /// stands for (a model to show, a Condition Watcher with its own Actions). No Variable is involved, so every
    /// copy of a prefab draws for itself.
    /// </summary>
    public sealed class RandomPickAction : ActionBase
    {
        [Serializable]
        public struct Choice
        {
            public GameObject target;

            [Min(0f)]
            public float weight;
        }

        [Tooltip("One of these is turned on and the others are turned off. An object with twice the Weight of another comes up twice as often, and a Weight of 0 never does.")]
        public List<Choice> choices = new List<Choice>();

        public override void Execute()
        {
            GameObject picked = Draw();
            if (picked == null) return; // nothing to choose from: leave everything as it is

            foreach (Choice choice in choices)
            {
                if (choice.target != null && choice.target != picked) choice.target.SetActive(false);
            }

            // Off then on, so that an object drawn twice in a row starts over.
            if (picked != gameObject) picked.SetActive(false);
            picked.SetActive(true);
        }

        private GameObject Draw()
        {
            float total = 0f;
            foreach (Choice choice in choices)
            {
                if (choice.target != null) total += Mathf.Max(0f, choice.weight);
            }

            if (total <= 0f) return null;

            float roll = UnityEngine.Random.value * total;
            GameObject picked = null;

            foreach (Choice choice in choices)
            {
                if (choice.target == null || choice.weight <= 0f) continue;

                picked = choice.target;
                roll -= choice.weight;
                if (roll < 0f) break;
            }

            return picked;
        }

        public override bool TryGetValidationWarning(out string message)
        {
            float total = 0f;

            foreach (Choice choice in choices)
            {
                if (choice.target == null) continue;

                total += Mathf.Max(0f, choice.weight);

                // Turning this one off would switch off the zone itself.
                if (transform.IsChildOf(choice.target.transform))
                {
                    message = $"{choice.target.name} holds this Action - list its children instead.";
                    return true;
                }
            }

            if (total <= 0f)
            {
                message = "There's nothing to pick - add an object with a Weight above 0.";
                return true;
            }

            message = null;
            return false;
        }
    }
}
