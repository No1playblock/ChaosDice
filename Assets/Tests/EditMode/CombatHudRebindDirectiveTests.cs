using System;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class CombatHudRebindDirectiveTests
    {
        [Test]
        public void InitializeCombatHud_UnbindsPreviousRuleFeedbackBeforeConstructingReplacement()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void InitializeCombatHud()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void CacheBoardUpgradeUiReferences()", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var method = source.Substring(methodStart, methodEnd - methodStart);
            var unbind = method.IndexOf("combatHud.UnbindRuleFeedbackEvents();", StringComparison.Ordinal);
            var replacement = method.IndexOf("combatHud = new CombatHud(", StringComparison.Ordinal);

            Assert.That(unbind, Is.GreaterThanOrEqualTo(0));
            Assert.That(replacement, Is.GreaterThan(unbind));
        }

        [Test]
        public void InitializeCombatHud_RebindsReplacementWhenEventsWereBound()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void InitializeCombatHud()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void CacheBoardUpgradeUiReferences()", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var method = source.Substring(methodStart, methodEnd - methodStart);

            Assert.That(method, Does.Contain("if (combatHudEventsBound)"));
        }

        [Test]
        public void OnDisable_ClearsCombatHudEventsBoundFlag()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void OnDisable()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private IEnumerator Start()", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var method = source.Substring(methodStart, methodEnd - methodStart);

            Assert.That(method, Does.Contain("combatHudEventsBound = false;"));
        }
    }
}
