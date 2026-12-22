using System.Collections.Generic;

namespace ChalkLess.Core
{
    /// <summary>
    /// Holds presses in the order they arrived so slow frames cannot merge or drop them. The reader takes one at a
    /// time. A press that waited too long is thrown away: a late command must not surprise someone who is cutting.
    /// </summary>
    public sealed class PressQueue<T>
    {
        private readonly Queue<(T Press, double Time)> waiting = new Queue<(T, double)>();
        private readonly int capacity;
        private readonly double maxAge;

        /// <param name="capacity">Presses kept at most. Further ones are ignored until there is room.</param>
        /// <param name="maxAge">Seconds a press may wait before it is dropped.</param>
        public PressQueue(int capacity, double maxAge)
        {
            this.capacity = capacity;
            this.maxAge = maxAge;
        }

        public int Count => waiting.Count;

        public bool Add(T press, double time)
        {
            if (waiting.Count >= capacity) return false;
            waiting.Enqueue((press, time));
            return true;
        }

        /// <summary>Takes the oldest press that is still fresh.</summary>
        public bool TryTake(double now, out T press)
        {
            while (waiting.Count > 0)
            {
                var next = waiting.Dequeue();
                if (now - next.Time > maxAge) continue;
                press = next.Press;
                return true;
            }
            press = default;
            return false;
        }

        public void Clear() => waiting.Clear();
    }
}
