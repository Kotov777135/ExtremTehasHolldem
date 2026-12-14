using ExtremeTexasHoldem.Game;
using NUnit.Framework;

namespace ExtremeTexasHoldem.Tests
{
    [TestFixture]
    public class DuelTests
    {
        private static Card C(int rank, Suit suit) => new Card((Rank)rank, suit);

        // Сильная рука: A♥ K♦, слабая: 2♣ 7♦
        private static Duel Make(bool playerStrong)
        {
            var a = new[] { C(14, Suit.Hearts), C(13, Suit.Diamonds) };
            var b = new[] { C(2, Suit.Clubs), C(7, Suit.Diamonds) };
            var p = playerStrong ? a : b;
            var e = playerStrong ? b : a;
            return new Duel(() => new[]
            {
                p[0], p[1], e[0], e[1],
                C(3, Suit.Spades), C(8, Suit.Hearts), C(9, Suit.Clubs), C(11, Suit.Diamonds), C(4, Suit.Spades),
                C(14, Suit.Spades)
            });
        }

        [Test]
        public void EarlyAttackDamagesEnemyAndSpringHeals()
        {
            var duel = Make(true);
            duel.Attack();
            Assert.That(duel.EnemyHp, Is.EqualTo(25 - 12 + 2));
        }

        [Test]
        public void LosingAttackDamagesPlayer()
        {
            var duel = Make(false);
            duel.Attack();
            Assert.That(duel.PlayerHp, Is.EqualTo(40 - 12));
        }

        [Test]
        public void RetreatAfterRiverCostsTwo()
        {
            var duel = Make(true);
            duel.Wait(); duel.Wait(); duel.Wait();
            Assert.That(duel.PlayerHp, Is.EqualTo(38));
        }

        [Test]
        public void SwapWorksOncePerFight()
        {
            var duel = Make(false);
            duel.Swap(0);
            Assert.That(duel.PlayerCard(0), Is.EqualTo(C(14, Suit.Spades)));
            Assert.That(duel.CanSwap, Is.False);
        }

        [Test]
        public void CenterHitIsPerfectAndEdgeIsWeak()
        {
            Assert.That(Duel.Judge(0.5), Is.EqualTo(Strike.Perfect));
            Assert.That(Duel.Judge(0.95), Is.EqualTo(Strike.Weak));
        }

        [Test]
        public void PerfectStrikeParriesDamage()
        {
            var duel = Make(false);
            duel.Attack(Strike.Perfect);
            Assert.That(duel.PlayerHp, Is.EqualTo(40 - 8));
        }

        [Test]
        public void FuryDoublesDamageAndCostsEnergy()
        {
            var duel = Make(true);
            duel.Use(Ability.Fury);
            duel.Attack();
            Assert.That(duel.Energy, Is.EqualTo(0));
            Assert.That(duel.EnemyHp, Is.EqualTo(25 - 24 + 2));
        }

        [Test]
        public void AbilityNeedsEnergy()
        {
            var duel = Make(true);
            duel.Use(Ability.Fury);
            Assert.That(duel.CanUse(Ability.Peek), Is.False);
        }

        [Test]
        public void WeakStrikeHalvesDamage()
        {
            var duel = Make(true);
            duel.Attack(Strike.Weak);
            Assert.That(duel.EnemyHp, Is.EqualTo(25 - 6 + 2));
        }

        [Test]
        public void SpringVineBlocksSwapOfHeldCard()
        {
            var duel = Make(false);
            duel.Swap(1);
            Assert.That(duel.PlayerCard(1), Is.EqualTo(C(7, Suit.Diamonds)));
        }

        [Test]
        public void WinStreakAddsDamage()
        {
            var duel = Make(true);
            duel.Attack(); duel.Continue(); duel.Attack();
            Assert.That(duel.Streak, Is.EqualTo(2));
            Assert.That(duel.EnemyHp, Is.EqualTo(0)); // 15 − (12 + 3)
            Assert.That(duel.NeedsPerk, Is.True);
        }

        [Test]
        public void DefeatRestartsSameFight()
        {
            var duel = Make(false);
            for (int i = 0; i < 4; i++) { duel.Attack(); if (duel.Step != Step.Defeat) duel.Continue(); }
            Assert.That(duel.Step, Is.EqualTo(Step.Defeat));
            duel.Continue();
            Assert.That(duel.PlayerHp, Is.EqualTo(Duel.MaxPlayerHp));
            Assert.That(duel.Enemy.Name, Is.EqualTo("Весна"));
        }
    }
}
