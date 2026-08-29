using System;
using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class CombatHudSingleInstanceDirectiveTests
    {
        [Test]
        public void InitializeCombatHud_ReturnsBeforeConstructingWhenInstanceExists()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void InitializeCombatHud()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void CacheBoardUpgradeUiReferences()", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var method = source.Substring(methodStart, methodEnd - methodStart);
            var guard = method.IndexOf("if (combatHud != null)", StringComparison.Ordinal);
            var earlyReturn = method.IndexOf("return;", guard, StringComparison.Ordinal);
            var replacement = method.IndexOf("combatHud = new CombatHud(", StringComparison.Ordinal);

            Assert.That(guard, Is.GreaterThanOrEqualTo(0));
            Assert.That(earlyReturn, Is.GreaterThan(guard));
            Assert.That(replacement, Is.GreaterThan(earlyReturn));
        }

        [Test]
        public void InitializeCombatHud_HasNoInstanceReplacementBindingLogic()
        {
            var source = TestSourceReader.Ui("Root");
            var methodStart = source.IndexOf("private void InitializeCombatHud()", StringComparison.Ordinal);
            var methodEnd = source.IndexOf("private void CacheBoardUpgradeUiReferences()", methodStart, StringComparison.Ordinal);

            Assert.That(methodStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(methodEnd, Is.GreaterThan(methodStart));
            var method = source.Substring(methodStart, methodEnd - methodStart);

            Assert.That(method, Does.Not.Contain("Unbind"));
            Assert.That(method, Does.Not.Contain("Bind"));
        }

        [Test]
        public void CombatHudConstructor_UsesAtLeastSixAccessors()
        {
            var source = TestSourceReader.Ui("EntityVisibility");
            var constructorStart = source.IndexOf("internal CombatHud(", StringComparison.Ordinal);
            var constructorEnd = source.IndexOf("        {", constructorStart, StringComparison.Ordinal);

            Assert.That(constructorStart, Is.GreaterThanOrEqualTo(0));
            Assert.That(constructorEnd, Is.GreaterThan(constructorStart));
            var signature = source.Substring(constructorStart, constructorEnd - constructorStart);
            var accessorCount = 0;
            var cursor = 0;
            while ((cursor = signature.IndexOf("Func<", cursor, StringComparison.Ordinal)) >= 0)
            {
                accessorCount++;
                cursor += "Func<".Length;
            }

            Assert.That(accessorCount, Is.GreaterThanOrEqualTo(6));
        }
    }
}
