using System.Collections;
using UnityEngine.TestTools;

namespace ChaosDice.Tests.DeathLifecycle
{
    public sealed class DeathLifecyclePlayModeTests
    {
        [UnityTest]
        public IEnumerator W1Grunt_VfxEnabled_RealLifecycle() => Run(true);

        [UnityTest]
        public IEnumerator W1Grunt_VfxDisabled_RealLifecycle() => Run(false);

        private static IEnumerator Run(bool vfx)
        {
            using (var harness = new DeathLifecycleHarness(vfx))
            {
                harness.RunSchedule();
                yield return null;
                harness.FinishSchedule();
            }
            yield return null;
        }
    }
}
