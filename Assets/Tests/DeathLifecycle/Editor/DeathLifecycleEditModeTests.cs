using NUnit.Framework;

namespace ChaosDice.Tests.DeathLifecycle
{
    public sealed class DeathLifecycleEditModeTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void W1Grunt_DeathRewardReturnSchedule(bool vfx)
        {
            using (var harness = new DeathLifecycleHarness(vfx))
            {
                harness.RunSchedule();
                harness.FinishSchedule();
            }
        }
    }
}
