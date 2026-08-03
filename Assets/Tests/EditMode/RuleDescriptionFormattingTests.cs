using NUnit.Framework;

namespace ChaosDice.Tests.EditMode
{
    public sealed class RuleDescriptionFormattingTests
    {
        [Test]
        public void NormalizeDescriptionForDisplay_RemovesEscapedAndActualLineBreaks()
        {
            const string description = "첫 문장\\n둘째 문장\r\n셋째 문장\r넷째 문장";

            var normalized = RuleDefinition.NormalizeDescriptionForDisplay(description);

            Assert.That(normalized, Is.EqualTo("첫 문장 둘째 문장 셋째 문장 넷째 문장"));
            Assert.That(normalized, Does.Not.Contain("\n"));
            Assert.That(normalized, Does.Not.Contain("\r"));
        }
    }
}
