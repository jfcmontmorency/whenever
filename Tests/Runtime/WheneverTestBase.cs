using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace JFCartier.Whenever.Tests
{
    /// <summary>
    /// Builds the small scenes the tests need from code, and destroys everything it made after each test.
    /// </summary>
    public abstract class WheneverTestBase
    {
        private readonly List<Object> m_Created = new List<Object>();

        [TearDown]
        public void DestroyCreated()
        {
            foreach (Object o in m_Created)
            {
                if (o != null) Object.Destroy(o);
            }

            m_Created.Clear();
        }

        protected GameObject Make(string name, Vector3 position = default)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            m_Created.Add(go);
            return go;
        }

        /// <summary>Destroys the object after the test, like everything made by the other helpers.</summary>
        protected T Track<T>(T created) where T : Object
        {
            m_Created.Add(created);
            return created;
        }

        protected T MakeAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            m_Created.Add(asset);
            return asset;
        }

        /// <summary>A 2 m trigger box at the origin with a Collider Event on it, logging turned off.</summary>
        protected ColliderEvent MakeZone()
        {
            GameObject go = Make("Zone");
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = Vector3.one * 2f;

            var zone = go.AddComponent<ColliderEvent>();
            zone.debugLog = DebugLogLevel.Off;
            return zone;
        }

        /// <summary>A Condition Watcher on its own GameObject, logging turned off.</summary>
        protected ConditionWatcher MakeWatcher()
        {
            var watcher = Make("Watcher").AddComponent<ConditionWatcher>();
            watcher.debugLog = DebugLogLevel.Off;
            return watcher;
        }

        /// <summary>
        /// Something to walk in and out of a zone: a box collider with a kinematic Rigidbody (a trigger only
        /// reports objects that have one), placed far away until it's moved.
        /// </summary>
        protected GameObject MakeMover(Vector3 position)
        {
            GameObject go = Make("Mover", position);
            go.AddComponent<BoxCollider>().size = Vector3.one * 0.5f;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            return go;
        }

        /// <summary>An Invoke Events Action whose run count is read back from the returned counter.</summary>
        protected Counter AddCounter(GameObject owner, List<ActionBase> list)
        {
            var action = owner.AddComponent<InvokeEventsAction>();
            var counter = new Counter();
            action.Events.AddListener(() => counter.Count++);
            list.Add(action);
            return counter;
        }

        protected static IEnumerator Settle(int steps = 3)
        {
            for (int i = 0; i < steps; i++) yield return new WaitForFixedUpdate();
            yield return null; // let Update run after the trigger callbacks
        }

        protected sealed class Counter
        {
            public int Count;
        }
    }
}
