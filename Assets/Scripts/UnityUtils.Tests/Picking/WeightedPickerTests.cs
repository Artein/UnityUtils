using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using UnityUtils.Picking;

namespace Picking
{
    [TestFixture]
    public class WeightedPickerTests
    {
        private const string Letters = "ABCDEFG";

        [Test]
        public void NothingComesTwiceInARow([Values(2, 3, 7)] int count, [Values(0f, 1f, 10f)] float growth)
        {
            var picks = Picks(Filled(new WeightedPicker<char>(new Random(1), growth: growth), count), 2000);

            ShortestGap(picks).Should().BeGreaterOrEqualTo(1);
            picks.Distinct().Should().HaveCount(count);
        }

        [Test]
        public void AsManyOthersAsWantedComeInBetween([Values(0, 1, 2, 3, 5)] int gap)
        {
            var picks = Picks(Filled(new WeightedPicker<char>(new Random(2), gap), Letters.Length), 5000);

            ShortestGap(picks).Should().Be(gap);
        }

        [Test]
        public void AnItemCanHaveAGapOfItsOwn()
        {
            var picker = new WeightedPicker<char>(new Random(3)) { { 'R', 4f, 0 }, 'U', 'N', 'S' };
            var picks = Picks(picker, 2000);

            Repeated(picks).Should().Equal('R');
        }

        [Test]
        public void WithTooFewItemsTheyComeInTurns()
        {
            var picks = Picks(Filled(new WeightedPicker<char>(new Random(4), gap: 5), count: 3), 30);

            ShortestGap(picks).Should().Be(2);
            picks.Take(3).Should().OnlyHaveUniqueItems();
            picks.Skip(3).Should().Equal(picks.Take(27));
        }

        [Test]
        public void TheOnlyItemAlwaysComes()
        {
            Picks(new WeightedPicker<char>(new Random(5)) { 'A' }, 3).Should().Equal('A', 'A', 'A');
        }

        [Test]
        public void AnItemWithTwiceTheWeightComesTwiceAsOften()
        {
            var picks = Picks(new WeightedPicker<char>(new Random(6), gap: 0, growth: 0f) { 'A', { 'B', 2f }, 'C' }, 20000);

            picks.Count(p => p == 'B').Should().BeInRange(9700, 10300);
            picks.Count(p => p == 'A').Should().BeInRange(4700, 5300);
        }

        [Test]
        public void NoWeightIsTooLargeOrTooSmall([Values(float.Epsilon, float.MaxValue)] float weight, [Values(0f, float.MaxValue)] float growth)
        {
            var picks = Picks(new WeightedPicker<char>(new Random(15), gap: 0, growth) { { 'A', weight }, { 'B', weight } }, 20000);

            picks.Count(p => p == 'A').Should().BeInRange(9700, 10300);
        }

        [Test]
        public void AnItemThatWaitsGetsMoreLikely()
        {
            var luck = new Luck();
            var picker = new WeightedPicker<char>(luck) { 'A', 'B', 'C' };

            luck.Value = 0.0;
            picker.Pick().Should().Be('A');
            luck.Value = 0.49; // B and C waited equally long.
            picker.Pick().Should().Be('B');
            luck.Value = 0.26; // A is just ready again. C waited for two picks, so it is three times as likely.
            picker.Pick().Should().Be('C');
        }

        [Test]
        public void AnItemThatJustRestedIsNotAsLikely()
        {
            var luck = new Luck();
            var picker = new WeightedPicker<char>(luck) { 'A', 'B', 'C' };

            luck.Value = 0.0;
            picker.Pick();
            picker.Pick();
            luck.Value = 0.24;
            picker.Pick().Should().Be('A');
        }

        [Test]
        public void WithGrowthNothingStaysAwayForLong()
        {
            var without = Picks(Filled(new WeightedPicker<char>(new Random(7), growth: 0f), Letters.Length), 5000);
            var with = Picks(Filled(new WeightedPicker<char>(new Random(7), growth: 1f), Letters.Length), 5000);

            LongestGap(with).Should().BeLessThan(LongestGap(without) / 2);
        }

        [Test]
        public void TheSameSeedGivesTheSameOrder()
        {
            var one = Picks(Filled(new WeightedPicker<char>(new Random(8)), Letters.Length), 100);
            var two = Picks(Filled(new WeightedPicker<char>(new Random(8)), Letters.Length), 100);

            one.Should().Equal(two);
        }

        [Test]
        public void LuckAtItsLimitPicksTheLastItem()
        {
            var picker = new WeightedPicker<char>(new Luck { Value = 1.0 }) { { 'A', 0.1f }, { 'B', 0.2f }, { 'C', 0.3f } };

            picker.Pick().Should().Be('C');
        }

        [Test]
        public void ItKnowsItsItems()
        {
            var picker = new WeightedPicker<char>(new Random(9)) { 'A', { 'B', 2f } };

            picker.Should().Equal('A', 'B');
            picker.Count.Should().Be(2);
        }

        [Test]
        public void WithoutItemsThereIsNothingToPick()
        {
            Action pick = () => new WeightedPicker<char>(new Random(10)).Pick();

            pick.Should().Throw<InvalidOperationException>();
        }

        [Test]
        public void TheSameItemIsNotTakenTwice()
        {
            var picker = new WeightedPicker<char>(new Random(11)) { 'A' };
            Action add = () => picker.Add('A');

            add.Should().Throw<ArgumentException>();
            picker.Count.Should().Be(1);
        }

        [Test]
        public void AWeightIsAboveZero([Values(0f, -1f, float.NaN, float.PositiveInfinity)] float weight)
        {
            Action add = () => new WeightedPicker<char>(new Random(12)).Add('A', weight);

            add.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Test]
        public void AGrowthIsNotBelowZero([Values(-0.1f, float.NaN, float.PositiveInfinity)] float growth)
        {
            Action create = () => _ = new WeightedPicker<char>(new Random(13), growth: growth);

            create.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Test]
        public void AGapIsNotBelowZero()
        {
            Action create = () => _ = new WeightedPicker<char>(new Random(14), gap: -1);
            Action add = () => new WeightedPicker<char>(new Random(14)).Add('A', weight: 1f, gap: -1);

            create.Should().Throw<ArgumentOutOfRangeException>();
            add.Should().Throw<ArgumentOutOfRangeException>();
        }

        [Test]
        public void ItNeedsARandom()
        {
            Action create = () => _ = new WeightedPicker<char>(random: null);

            create.Should().Throw<ArgumentNullException>();
        }

        private static WeightedPicker<char> Filled(WeightedPicker<char> picker, int count)
        {
            foreach (var letter in Letters.Take(count))
            {
                picker.Add(letter);
            }

            return picker;
        }

        private static List<char> Picks(WeightedPicker<char> picker, int count)
        {
            return Enumerable.Range(0, count).Select(_ => picker.Pick()).ToList();
        }

        private static int ShortestGap(List<char> picks)
        {
            return Gaps(picks).Min();
        }

        private static int LongestGap(List<char> picks)
        {
            return Gaps(picks).Max();
        }

        private static IEnumerable<int> Gaps(List<char> picks)
        {
            var last = new Dictionary<char, int>();

            for (var i = 0; i < picks.Count; i++)
            {
                if (last.TryGetValue(picks[i], out var before)) yield return i - before - 1;
                last[picks[i]] = i;
            }
        }

        private static IEnumerable<char> Repeated(List<char> picks)
        {
            return picks.Skip(1).Where((p, i) => p == picks[i]).Distinct();
        }

        private sealed class Luck : Random
        {
            public double Value;

            public override double NextDouble()
            {
                return Value;
            }
        }
    }
}
