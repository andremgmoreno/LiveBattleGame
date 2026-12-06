using NUnit.Framework;

namespace LiveBattleGame.Tests
{
    public class BattleEventTests
    {
        [Test]
        public void Constructor_StoresSideTypeAndDefaultValue()
        {
            var battleEvent = new BattleEvent(
                FighterSide.Right,
                BattleEventType.Tap
            );

            Assert.That(battleEvent.Side, Is.EqualTo(FighterSide.Right));
            Assert.That(battleEvent.Type, Is.EqualTo(BattleEventType.Tap));
            Assert.That(battleEvent.Value, Is.EqualTo(1));
        }

        [Test]
        public void Constructor_StoresExplicitValue()
        {
            var battleEvent = new BattleEvent(
                FighterSide.Left,
                BattleEventType.Gift,
                7
            );

            Assert.That(battleEvent.Value, Is.EqualTo(7));
        }
    }
}
