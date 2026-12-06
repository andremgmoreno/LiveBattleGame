using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace LiveBattleGame.Tests
{
    public class BattleActionQueueSelectorTests
    {
        [Test]
        public void TakeNext_ReturnsHighestPriorityAndPreservesOtherOrder()
        {
            var first = CreateAction("first");
            var highest = CreateAction("highest");
            var last = CreateAction("last");
            var queue = new Queue<BattleAction>(new[] { first, highest, last });

            BattleAction selected = BattleActionQueueSelector.TakeNext(
                queue,
                action => action.Username == "highest" ? 5 : 1
            );

            Assert.That(selected, Is.SameAs(highest));
            Assert.That(queue, Is.EqualTo(new[] { first, last }));
        }

        [Test]
        public void TakeNext_UsesFifoOrderWhenPrioritiesTie()
        {
            var first = CreateAction("first");
            var second = CreateAction("second");
            var third = CreateAction("third");
            var queue = new Queue<BattleAction>(new[] { first, second, third });

            BattleAction selected = BattleActionQueueSelector.TakeNext(
                queue,
                _ => 3
            );

            Assert.That(selected, Is.SameAs(first));
            Assert.That(queue, Is.EqualTo(new[] { second, third }));
        }

        [Test]
        public void TakeNext_RemovesOnlyOneOccurrenceOfSameActionReference()
        {
            var repeated = CreateAction("repeat");
            var queue = new Queue<BattleAction>(new[] { repeated, repeated });

            BattleAction selected = BattleActionQueueSelector.TakeNext(
                queue,
                _ => 2
            );

            Assert.That(selected, Is.SameAs(repeated));
            Assert.That(queue, Has.Count.EqualTo(1));
            Assert.That(queue.Peek(), Is.SameAs(repeated));
        }

        [Test]
        public void TakeNext_ReturnsNullForNullOrEmptyQueue()
        {
            Assert.That(
                BattleActionQueueSelector.TakeNext(null, _ => 1),
                Is.Null
            );
            Assert.That(
                BattleActionQueueSelector.TakeNext(
                    new Queue<BattleAction>(),
                    _ => 1
                ),
                Is.Null
            );
        }

        [Test]
        public void TakeNext_ReturnsNullWhenPriorityProviderIsNullAndKeepsQueue()
        {
            var action = CreateAction("keep");
            var queue = new Queue<BattleAction>(new[] { action });

            BattleAction selected = BattleActionQueueSelector.TakeNext(queue, null);

            Assert.That(selected, Is.Null);
            Assert.That(queue, Is.EqualTo(new[] { action }));
        }

        [Test]
        public void TakeNext_LeavesQueueUntouchedWhenPriorityProviderThrows()
        {
            var first = CreateAction("first");
            var second = CreateAction("second");
            var queue = new Queue<BattleAction>(new[] { first, second });

            Assert.Throws<InvalidOperationException>(() =>
                BattleActionQueueSelector.TakeNext(
                    queue,
                    _ => throw new InvalidOperationException("priority failed")
                )
            );

            Assert.That(queue, Is.EqualTo(new[] { first, second }));
        }

        [Test]
        public void TakeNext_ReturnsNullAndKeepsQueueWhenNoActionIsEligible()
        {
            var action = CreateAction("ineligible");
            var queue = new Queue<BattleAction>(new[] { action });

            BattleAction selected = BattleActionQueueSelector.TakeNext(
                queue,
                _ => -1
            );

            Assert.That(selected, Is.Null);
            Assert.That(queue, Is.EqualTo(new[] { action }));
        }

        private static BattleAction CreateAction(string username)
        {
            return new BattleAction(
                FighterSide.Left,
                BattleAction.BattleActionType.StrongAttack,
                username: username
            );
        }
    }
}
