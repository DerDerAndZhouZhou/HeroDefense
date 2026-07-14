using System;
using System.Linq;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class ShanhaijingWaveFactoryTests
    {
        [Test]
        public void ShanhaijingRow_HasEightEnemiesAndThreeOrFourArchetypes()
        {
            var row = ShanhaijingWaveFactory.CreateRow("row-1", 0.92d, 120, 12345);

            Assert.That(row.Count, Is.EqualTo(8));
            Assert.That(
                row.Select(item => item.ArchetypeId).Distinct().Count(),
                Is.InRange(3, 4));
            Assert.That(row.Select(item => item.Id).Distinct().Count(), Is.EqualTo(8));
        }

        [Test]
        public void Formation_UsesConfiguredRowSize()
        {
            var formation = new EnemyFormationController(0.55d, 8);
            var row = ShanhaijingWaveFactory.CreateRow("row-2", 0.92d, 120, 8);

            Assert.Throws<ArgumentException>(() =>
                formation.SpawnNormalRow(row.Take(7).ToArray()));
            formation.SpawnNormalRow(row);

            Assert.That(formation.NormalRowSize, Is.EqualTo(8));
            Assert.That(formation.AliveEnemyCount, Is.EqualTo(8));
        }

        [Test]
        public void Factory_IsDeterministicAndValidatesInputs()
        {
            var first = ShanhaijingWaveFactory.CreateRow("row", 0.9d, 100, 77);
            var second = ShanhaijingWaveFactory.CreateRow("row", 0.9d, 100, 77);

            Assert.That(
                first.Select(item => item.ArchetypeId),
                Is.EqualTo(second.Select(item => item.ArchetypeId)));
            Assert.Throws<ArgumentException>(() =>
                ShanhaijingWaveFactory.CreateRow("", 0.9d, 100, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                ShanhaijingWaveFactory.CreateRow("row", 0d, 100, 1));
        }
    }
}

