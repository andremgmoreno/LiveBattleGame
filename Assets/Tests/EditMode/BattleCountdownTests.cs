using NUnit.Framework;

namespace LiveBattleGame.Tests
{
    public class BattleCountdownTests
    {
        private BattleCountdown countdown;

        [SetUp]
        public void SetUp()
        {
            countdown = new BattleCountdown();
        }

        [Test]
        public void Reset_SetsDurationAndStopsCountdown()
        {
            countdown.Start();

            countdown.Reset(30f);

            Assert.That(countdown.RemainingSeconds, Is.EqualTo(30f));
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.IsExpired, Is.False);
        }

        [Test]
        public void Advance_DoesNotChangeTimeBeforeStart()
        {
            countdown.Reset(10f);

            bool expired = countdown.Advance(4f);

            Assert.That(expired, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(10f));
        }

        [Test]
        public void Advance_ReducesRemainingTimeWithoutExpiring()
        {
            countdown.Reset(10f);
            countdown.Start();

            bool expired = countdown.Advance(3.5f);

            Assert.That(expired, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(6.5f).Within(0.0001f));
            Assert.That(countdown.IsRunning, Is.True);
            Assert.That(countdown.IsExpired, Is.False);
        }

        [Test]
        public void Advance_ExpiresOnceAndClampsRemainingTimeToZero()
        {
            countdown.Reset(2f);
            countdown.Start();

            bool expired = countdown.Advance(2.5f);

            Assert.That(expired, Is.True);
            Assert.That(countdown.RemainingSeconds, Is.Zero);
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.IsExpired, Is.True);
            Assert.That(countdown.Advance(1f), Is.False);
        }

        [Test]
        public void Advance_ExpiresOnExactBoundary()
        {
            countdown.Reset(1f);
            countdown.Start();

            Assert.That(countdown.Advance(1f), Is.True);
            Assert.That(countdown.RemainingSeconds, Is.Zero);
            Assert.That(countdown.IsExpired, Is.True);
        }

        [Test]
        public void Reset_ClearsPreviouslyExpiredState()
        {
            countdown.Reset(1f);
            countdown.Start();
            countdown.Advance(1f);

            countdown.Reset(5f);

            Assert.That(countdown.IsExpired, Is.False);
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(5f));
        }

        [Test]
        public void Stop_PausesCountdownWithoutMarkingItExpired()
        {
            countdown.Reset(5f);
            countdown.Start();
            countdown.Stop();

            Assert.That(countdown.Advance(2f), Is.False);
            Assert.That(countdown.RemainingSeconds, Is.EqualTo(5f));
            Assert.That(countdown.IsRunning, Is.False);
            Assert.That(countdown.IsExpired, Is.False);
        }
    }
}
