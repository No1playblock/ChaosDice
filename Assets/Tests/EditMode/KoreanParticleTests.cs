using NUnit.Framework;

namespace ChaosDice.Tests
{
    public sealed class KoreanParticleTests
    {
        [TestCase("노장", "이가")]
        [TestCase("대박", "이가")]
        [TestCase("럭키", "가")]
        [TestCase("번개", "가")]
        [TestCase("오뚝이", "가")]
        [TestCase("장고", "가")]
        [TestCase("", "가")]
        [TestCase("Luna", "가")]
        public void SubjectParticle_SelectsByFinalConsonant(string word, string expected)
        {
            Assert.That(ChaosDiceUGUIHelpers.SubjectParticle(word), Is.EqualTo(expected));
        }
    }
}
