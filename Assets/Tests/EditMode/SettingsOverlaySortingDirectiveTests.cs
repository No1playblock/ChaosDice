using System;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class SettingsOverlaySortingDirectiveTests
    {
        [Test]
        public void ApplyEntityLayerOrder_PlacesSettingsAbovePauseWithRaycaster()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void ApplyEntityLayerOrder()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void RefreshDebugState()", methodStart, StringComparison.Ordinal);
            if (methodStart < 0 || methodEnd <= methodStart)
            {
                throw new InvalidOperationException("ApplyEntityLayerOrder method boundary was not found.");
            }

            var method = source.Substring(methodStart, methodEnd - methodStart);
            const string pauseCall = "ConfigureLayerCanvas(pauseOverlayPanel, 53, true)";
            const string settingsCall = "ConfigureLayerCanvas(settingsOverlayPanel, 55, true)";
            var pauseIndex = method.IndexOf(pauseCall, StringComparison.Ordinal);
            var settingsIndex = method.IndexOf(settingsCall, StringComparison.Ordinal);

            Assert.That(method, Does.Contain(settingsCall));
            Assert.That(pauseIndex, Is.GreaterThanOrEqualTo(0).And.LessThan(settingsIndex));
        }
    }
}
