// Play Mode compile/runtime gate for SimplePlayModeSimHost (Refs DRG-253).
// The host must compile as ICoordinationFacts so Play Mode smoke can start.
#if UNITY_5_3_OR_NEWER
using System.Collections;
using NUnit.Framework;
using ProjectAegis.Delegation.UnityAdapter.CommandReview;
using ProjectAegis.Unity.Runtime;
using UnityEngine;
using UnityEngine.TestTools;

namespace ProjectAegis.Unity.Tests
{
    public sealed class SimplePlayModeSimHostPlayModeTests
    {
        [UnityTest]
        public IEnumerator Host_compiles_and_exposes_coordination_facts()
        {
            LogAssert.ignoreFailingMessages = true;

            var go = new GameObject("simple-playmode-sim-host");
            try
            {
                var host = go.AddComponent<SimplePlayModeSimHost>();
                yield return null;

                Assert.That(host, Is.InstanceOf<ICoordinationFacts>());
                var facts = (ICoordinationFacts)host;
                Assert.That(facts.Packages, Is.Not.Null.And.Not.Empty);
                Assert.That(facts.Coverage, Is.Not.Null);
                Assert.That(facts.Intents, Is.Not.Null);
                Assert.That(facts.Assignments, Is.Not.Null);
            }
            finally
            {
                Object.Destroy(go);
            }
        }
    }
}
#endif
