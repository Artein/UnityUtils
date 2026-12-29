using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityUtils.Picking
{
    /// <summary>
    /// Picks one of its items at random, and does not bring the same one back too soon. A picked item rests until enough others came. An item
    /// that waits gets more likely with every pick, so none stays away for long.
    /// </summary>
    /// <example>
    /// <code>
    /// var words = new WeightedPicker&lt;string&gt;(new Random(), gap: 2) { "BONK!", "CLANG!", "THUD!", { "KAPOW!", 0.5f } };
    /// var word = words.Pick();
    /// </code>
    /// </example>
    public sealed class WeightedPicker<T> : IReadOnlyCollection<T>
    {
        private readonly Random _random;
        private readonly int _gap;
        private readonly float _growth;
        private readonly List<Entry> _entries = new();

        public int Count => _entries.Count;

        /// <param name="random">Where the luck comes from. With the same seed the items come in the same order.</param>
        /// <param name="gap">How many others have to come before a picked item can come again. With 0 it can come twice in a row.</param>
        /// <param name="growth">
        /// What an item gains with every pick that it waits, in parts of its own weight. With 1 it is twice as likely after one pick and three
        /// times after two. With 0 waiting changes nothing.
        /// </param>
        public WeightedPicker(Random random, int gap = 1, float growth = 1f)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _gap = Gap(gap);
            _growth = growth >= 0f && !float.IsInfinity(growth) ? growth : throw new ArgumentOutOfRangeException(nameof(growth), growth, "Not below 0");
        }

        /// <param name="item">What can be picked. Every item is there only once. To make it more likely, give it a larger weight.</param>
        /// <param name="weight">How likely the item is beside the others: with 2 it starts with twice the chance of an item with 1.</param>
        public void Add(T item, float weight = 1f)
        {
            Add(item, weight, _gap);
        }

        /// <param name="item">What can be picked. Every item is there only once. To make it more likely, give it a larger weight.</param>
        /// <param name="weight">How likely the item is beside the others: with 2 it starts with twice the chance of an item with 1.</param>
        /// <param name="gap">How many others have to come before this item can come again, if it differs from the rest.</param>
        public void Add(T item, float weight, int gap)
        {
            if (!(weight > 0f) || float.IsInfinity(weight)) throw new ArgumentOutOfRangeException(nameof(weight), weight, "Above 0");

            foreach (var entry in _entries)
            {
                if (EqualityComparer<T>.Default.Equals(entry.Item, item)) throw new ArgumentException($"{item} is already there", nameof(item));
            }

            _entries.Add(new Entry(item, weight, Gap(gap)));
        }

        /// <summary>The next item. If all of them still rest, because there are too few for the gap, the one that is ready first comes.</summary>
        public T Pick()
        {
            if (_entries.Count == 0) throw new InvalidOperationException("Nothing to pick from");

            var ready = int.MaxValue;

            foreach (var entry in _entries)
            {
                ready = Math.Min(ready, entry.Rest);
            }

            var sum = 0.0;

            foreach (var entry in _entries)
            {
                if (entry.Rest == ready) sum += Chance(entry);
            }

            var left = _random.NextDouble() * sum;
            Entry picked = null;

            foreach (var entry in _entries)
            {
                if (entry.Rest != ready) continue;
                picked = entry; // The last one stays if rounding leaves a tiny rest.
                left -= Chance(entry);
                if (left < 0.0) break;
            }

            foreach (var entry in _entries)
            {
                if (entry == picked)
                {
                    entry.Rest = entry.Gap;
                    entry.Waited = 0;
                }
                else if (entry.Rest > 0)
                {
                    entry.Rest--;
                }
                else
                {
                    entry.Waited++;
                }
            }

            return picked.Item;
        }

        public IEnumerator<T> GetEnumerator()
        {
            foreach (var entry in _entries)
            {
                yield return entry.Item;
            }
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        private static int Gap(int gap)
        {
            return gap >= 0 ? gap : throw new ArgumentOutOfRangeException(nameof(gap), gap, "Not below 0");
        }

        private double Chance(Entry entry)
        {
            return entry.Weight * (1.0 + (double)_growth * entry.Waited); // In double, no float is too large for the sum.
        }

        private sealed class Entry
        {
            public readonly T Item;
            public readonly float Weight;
            public readonly int Gap;

            /// <summary>How many others still have to come before it can be picked.</summary>
            public int Rest;

            /// <summary>For how many picks it could have come and did not.</summary>
            public long Waited;

            public Entry(T item, float weight, int gap)
            {
                Item = item;
                Weight = weight;
                Gap = gap;
            }
        }
    }
}
