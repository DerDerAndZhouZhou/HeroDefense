using System;
using GuardBridge.Core.Combat;
using NUnit.Framework;

namespace GuardBridge.Core.Tests
{
    public sealed class EnemyFormationControllerTests
    {
        [Test]
        public void NormalRowRequiresExactlyFourEnemies()
        {
            var formation = new EnemyFormationController(0.55d);

            Assert.Throws<ArgumentException>(() => formation.SpawnNormalRow(
                new[] { Spec("a", -0.2d), Spec("b", 0d), Spec("c", 0.2d) }));
            formation.SpawnNormalRow(new[]
            {
                Spec("a", -0.3d), Spec("b", -0.1d),
                Spec("c", 0.1d), Spec("d", 0.3d)
            });

            Assert.That(formation.AliveEnemyCount, Is.EqualTo(4));
            Assert.That(formation.Enemies, Has.All.Property("Kind").EqualTo(EnemyKind.Normal));
        }

        [Test]
        public void EnemiesKeepBranchXUntilSplitThenChasePlayer()
        {
            var formation = new EnemyFormationController(0.55d);
            formation.SpawnNormalRow(new[]
            {
                Spec("a", 0.40d), Spec("b", 0.50d),
                Spec("c", 0.60d), Spec("d", 0.70d)
            });

            formation.Step(0.25d, -0.5d);
            Assert.That(formation.FindEnemy("a").Progress, Is.EqualTo(0.65d).Within(0.000001d));
            Assert.That(formation.FindEnemy("a").X, Is.EqualTo(0.40d));
            formation.Step(0.20d, -0.5d);

            Assert.That(formation.FindEnemy("a").Progress, Is.EqualTo(0.45d).Within(0.000001d));
            Assert.That(formation.FindEnemy("a").X, Is.LessThan(0.40d));
        }

        [Test]
        public void ContactWithPlayerLatchesFailure()
        {
            var formation = new EnemyFormationController(0.55d);
            formation.SpawnNormalRow(new[]
            {
                Spec("a", 0.40d, 0.1d), Spec("b", 0.50d, 0.1d),
                Spec("c", 0.60d, 0.1d), Spec("d", 0.70d, 0.1d)
            });

            formation.Step(0.2d, 0d);

            Assert.That(formation.HasPlayerContact, Is.True);
            Assert.That(formation.ContactEnemyId, Is.Not.Null.And.Not.Empty);
        }

        [Test]
        public void BossSpawnsAloneOnlyAfterAllNormalEnemiesDie()
        {
            var formation = new EnemyFormationController(0.55d);
            formation.SpawnNormalRow(new[]
            {
                Spec("a", -0.3d), Spec("b", -0.1d),
                Spec("c", 0.1d), Spec("d", 0.3d)
            });

            Assert.Throws<InvalidOperationException>(() => formation.SpawnBoss(Spec("boss", 0.5d)));
            foreach (var id in new[] { "a", "b", "c", "d" })
            {
                Assert.That(formation.ApplyDamage(id, 20), Is.True);
            }

            formation.SpawnBoss(Spec("boss", 0.5d, 1.0d, 100));
            Assert.That(formation.AliveEnemyCount, Is.EqualTo(1));
            Assert.That(formation.FindEnemy("boss").Kind, Is.EqualTo(EnemyKind.Boss));
            Assert.Throws<InvalidOperationException>(() => formation.SpawnNormalRow(new[]
            {
                Spec("e", -0.3d), Spec("f", -0.1d),
                Spec("g", 0.1d), Spec("h", 0.3d)
            }));
        }

        private static EnemySpawnSpec Spec(
            string id,
            double x,
            double progress = 0.9d,
            int health = 20)
        {
            return new EnemySpawnSpec(id, x, progress, 1.0d, 2.0d, health);
        }
    }
}
