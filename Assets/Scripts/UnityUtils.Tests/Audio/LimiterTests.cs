using FluentAssertions;
using NUnit.Framework;
using UnityUtils.Audio;

namespace Audio
{
    [TestFixture]
    public class LimiterTests
    {
        [TestCase(0f)]
        [TestCase(0.3f)]
        [TestCase(-0.74f)]
        [TestCase(Limiter.Free)]
        public void QuietSamples_StayAsTheyAre(float sample)
        {
            Limiter.Bend(sample).Should().Be(sample);
        }

        [Test]
        public void Peaks_AreBent_AndKeepTheirOrder()
        {
            var before = Limiter.Free;

            for (var sample = Limiter.Free + 0.05f; sample < 1.6f; sample += 0.05f)
            {
                var bent = Limiter.Bend(sample);
                bent.Should().BeGreaterThan(before).And.BeLessThan(sample).And.BeLessThan(1f);
                Limiter.Bend(-sample).Should().Be(-bent);
                before = bent;
            }
        }

        [Test]
        public void ManySoundsAtOnce_AreNotCutOff()
        {
            Limiter.Bend(5f).Should().BeLessOrEqualTo(1f);
            Limiter.Bend(-5f).Should().BeGreaterOrEqualTo(-1f);
        }
    }
}
