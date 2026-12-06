using NUnit.Framework;

namespace LiveBattleGame.Tests
{
    public class LiveChatCommandResolverTests
    {
        [Test]
        public void TryResolve_RecognizesAttackIgnoringCaseAndSurroundingWhitespace()
        {
            bool matched = LiveChatCommandResolver.TryResolve(
                "  LEFT  ", "left", "right", out FighterSide side, out string giftId);

            Assert.That(matched, Is.True);
            Assert.That(side, Is.EqualTo(FighterSide.Left));
            Assert.That(giftId, Is.Null);
        }

        [TestCase("!heroiLEFT", "youtube_star")]
        [TestCase("!heroiRIGHT", "youtube_100")]
        [TestCase("!ultimateLEFT", "youtube_gold_coin")]
        [TestCase("!ultimateRIGHT", "youtube_thumbs_up")]
        public void TryResolve_MapsGiftCommands(string message, string expectedGiftId)
        {
            bool matched = LiveChatCommandResolver.TryResolve(
                message, "left", "right", out _, out string giftId);

            Assert.That(matched, Is.True);
            Assert.That(giftId, Is.EqualTo(expectedGiftId));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("unknown")]
        public void TryResolve_RejectsEmptyOrUnknownCommands(string message)
        {
            bool matched = LiveChatCommandResolver.TryResolve(
                message, "left", "right", out _, out string giftId);

            Assert.That(matched, Is.False);
            Assert.That(giftId, Is.Null);
        }

        [Test]
        public void TryResolve_DoesNotMatchAnEmptyConfiguredCharacterCommand()
        {
            bool matched = LiveChatCommandResolver.TryResolve(
                "!heroi", " ", null, out _, out string giftId);

            Assert.That(matched, Is.False);
            Assert.That(giftId, Is.Null);
        }
    }
}
