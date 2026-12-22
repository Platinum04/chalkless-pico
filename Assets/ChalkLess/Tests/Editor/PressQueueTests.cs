using ChalkLess.Core;
using NUnit.Framework;

namespace ChalkLess.Core.Tests
{
    public class PressQueueTests
    {
        [Test]
        public void PressesFromOneSlowFrameComeOutOneByOneInOrder()
        {
            var queue = new PressQueue<string>(8, 1);
            foreach (var key in new[] { "Tab", "Tab", "Enter" }) Assert.IsTrue(queue.Add(key, 10));
            foreach (var expected in new[] { "Tab", "Tab", "Enter" })
            {
                Assert.IsTrue(queue.TryTake(10.1, out var key));
                Assert.AreEqual(expected, key);
            }
            Assert.IsFalse(queue.TryTake(10.1, out _));
        }

        [Test]
        public void StalePressIsDroppedButAFreshOneBehindItSurvives()
        {
            var queue = new PressQueue<string>(8, 1);
            queue.Add("old", 0);
            queue.Add("new", 4.5);
            Assert.IsTrue(queue.TryTake(5, out var key));
            Assert.AreEqual("new", key);
        }

        [Test]
        public void FullQueueIgnoresMorePresses()
        {
            var queue = new PressQueue<int>(2, 1);
            Assert.IsTrue(queue.Add(1, 0));
            Assert.IsTrue(queue.Add(2, 0));
            Assert.IsFalse(queue.Add(3, 0));
            Assert.AreEqual(2, queue.Count);
        }

        [Test]
        public void ClearForgetsEverything()
        {
            var queue = new PressQueue<int>(2, 1);
            queue.Add(1, 0);
            queue.Clear();
            Assert.IsFalse(queue.TryTake(0, out _));
        }
    }
}
