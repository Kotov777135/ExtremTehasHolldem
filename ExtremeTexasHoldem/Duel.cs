using System;

namespace ExtremeTexasHoldem.Game
{
    public enum Step { Preflop, Flop, River, HandOver, Victory, Defeat }

    /// <summary>Точность удара: значение — поправка к урону.</summary>
    public enum Strike { Weak, Normal, Perfect }

    public enum Ability { Peek, Fury, Heal }

    public enum Trick { Vine, Burn, Steal, Freeze }
    public enum Mark { None, Fire, Drop, Spark }

    public sealed class Enemy
    {
        public Enemy(string name, int hp, string rule, Trick trick, int heal = 0, int extraDamage = 0)
        {
            Name = name; MaxHp = hp; Rule = rule;
            Heal = heal; ExtraDamage = extraDamage; Trick = trick;
        }
        public string Name { get; }
        public string Rule { get; }
        public int MaxHp { get; }
        public int Heal { get; }
        public int ExtraDamage { get; }
        public Trick Trick { get; }
    }

    /// <summary>Дуэль: комбинации наносят урон, масть старшей карты даёт эффект.</summary>
    public sealed class Duel
    {
        public const int MaxPlayerHp = 40;

        private static readonly Enemy[] Enemies =
        {
            new Enemy("Весна", 25, "Лечится. Лоза держит вашу карту", Trick.Vine, heal: 2),
            new Enemy("Лето", 28, "Бьёт сильнее и сжигает общую карту", Trick.Burn, extraDamage: 3),
            new Enemy("Осень", 30, "Листопад уносит вашу энергию", Trick.Steal),
            new Enemy("Зима", 32, "Мороз сковывает одну способность", Trick.Freeze)
        };

        private readonly Func<Card[]> _source;
        private readonly Card[] _player = new Card[2];
        private readonly Card[] _enemy = new Card[2];
        private readonly Card[] _board = new Card[5];
        private Card _spare;
        private int _bonus, _armor, _shift;
        private int _index;
        private bool _swapUsed, _shield, _poison;

        /// <param name="source">10 карт: 2 игрока, 2 врага, 5 общих, 1 для замены.</param>
        public Duel(Func<Card[]> source = null)
        {
            _source = source ?? RandomSource();
            StartFight();
        }

        public int Energy { get; private set; }
        public bool Peeked { get; private set; }
        public bool Fury { get; private set; }
        public static int Cost(Ability a) => a == Ability.Peek ? 1 : 2;
        public bool CanUse(Ability a) => IsDeciding && Energy >= Cost(a) && Frozen != a
            && !(a == Ability.Peek && Peeked) && !(a == Ability.Fury && Fury)
            && !(a == Ability.Heal && PlayerHp == MaxPlayerHp);

        public void Use(Ability a)
        {
            if (!CanUse(a)) return;
            Energy -= Cost(a);
            if (a == Ability.Peek) Peeked = true;
            else if (a == Ability.Fury) Fury = true;
            else PlayerHp = Math.Min(MaxPlayerHp, PlayerHp + 10);
        }

        public int Hands { get; private set; }
        public int BestStreak { get; private set; }
        public int Perfects { get; private set; }
        public string HandName => BoardCount < 3 || (BoardCount == 3 && Burnt >= 0 && Burnt < 3)
            ? "" : HandEvaluator.Describe(Evaluate(_player, BoardCount));
        public int Streak { get; private set; }
        public bool NeedsPerk => Step == Step.HandOver && EnemyHp == 0;
        public Step Step { get; private set; }
        public int PlayerHp { get; private set; }
        public int EnemyHp { get; private set; }
        public string Message { get; private set; }
        public Enemy Enemy => Enemies[_index];
        public Card PlayerCard(int i) => _player[i];
        public Card EnemyCard(int i) => _enemy[i];
        public Card BoardCard(int i) => _board[i];
        public bool IsDeciding => Step <= Step.River;
        public int BoardCount => Step == Step.Preflop ? 0 : Step == Step.Flop ? 3 : 5;
        public int Power => Step == Step.Preflop ? 4 : Step == Step.Flop ? 2 : 1;
        public bool CanSwap => IsDeciding && !_swapUsed;
        public int Vine => Enemy.Trick == Trick.Vine ? ((int)_spare.Rank + 1) % 2 : -1;
        public int Burnt => Enemy.Trick == Trick.Burn ? (int)_spare.Suit : -1;
        public Ability? Frozen => Enemy.Trick == Trick.Freeze ? (Ability)((int)_spare.Rank % 3) : null;
        public Mark MarkOf(int i)
        {
            int roll = ((int)_board[i].Rank * 3 + (int)_board[i].Suit + _shift) % 7;
            return roll < 3 && i != Burnt ? (Mark)(roll + 1) : Mark.None;
        }
        private int Count(Mark mark)
        {
            int count = 0;
            for (int i = 0; i < BoardCount; i++)
                if (MarkOf(i) == mark) count++;
            return count;
        }

        public void Swap(int i)
        {
            if (!CanSwap || i < 0 || i > 1 || i == Vine) return;
            _player[i] = _spare;
            _swapUsed = true;
            Message = "Карта заменена. До конца боя замен больше нет.";
        }

        public void Wait()
        {
            if (Step == Step.Preflop) Step = Step.Flop;
            else if (Step == Step.Flop) Step = Step.River;
            else if (Step == Step.River)
            {
                Damage(2);
                Streak = 0;
                Finish("Отступление: −2 здоровья.", _poison);
            }
        }

        /// <param name="marker">Положение метки от 0 до 1, центр — 0.5.</param>
        public static Strike Judge(double marker)
        {
            double miss = Math.Abs(marker - 0.5);
            return miss <= 0.08 ? Strike.Perfect : miss <= 0.25 ? Strike.Normal : Strike.Weak;
        }

        public void Attack(Strike strike = Strike.Normal)
        {
            if (!IsDeciding) return;
            int fire = Count(Mark.Fire), drop = Count(Mark.Drop), spark = Count(Mark.Spark);
            Hands++;
            if (strike == Strike.Perfect) Perfects++;
            HandValue mine = Evaluate(_player), theirs = Evaluate(_enemy);
            bool poisonPending = _poison;
            string text = "Ничья.";

            if (mine > theirs)
            {
                int hit = Power * 3 + (int)mine.Category * 2;
                hit += ApplySuit() + _bonus + Streak * 3 + (strike == Strike.Perfect ? 5 : 0);
                if (strike == Strike.Weak) hit /= 2;
                hit += fire * 4;
                if (Fury) hit *= 2;
                PlayerHp = Math.Min(MaxPlayerHp, PlayerHp + drop * 4);
                Energy = Math.Min(5, Energy + spark);
                Streak++;
                BestStreak = Math.Max(BestStreak, Streak);
                EnemyHp = Math.Max(0, EnemyHp - hit);
                text = HandEvaluator.Describe(mine) + ": урон врагу " + hit + ".";
            }
            else if (theirs > mine)
            {
                int hit = Power * 3 + (int)theirs.Category * 2 + Enemy.ExtraDamage;
                if (_shield) { hit = Math.Max(0, hit - 5); _shield = false; }
                hit += fire * 4;
                EnemyHp = Math.Min(Enemy.MaxHp, EnemyHp + drop * 4);
                int parry = strike == Strike.Perfect ? 4 : strike == Strike.Weak ? -3 : 0;
                hit = Math.Max(0, hit - _armor - parry);
                Streak = 0;
                Damage(hit);
                text = "У врага " + HandEvaluator.Describe(theirs) + ": вы теряете " + hit + ".";
            }
            Finish(text, poisonPending);
        }

        public void Continue()
        {
            if (IsDeciding) return;
            if (Step == Step.Defeat) StartFight();
            else if (Step == Step.Victory) { _index = _bonus = _armor = Hands = BestStreak = Perfects = 0; StartFight(); }
            else if (!NeedsPerk) Deal();
        }

        /// <summary>Награда за победу: 0 — сила (+3 урона), 1 — броня (−3 урона по вам).</summary>
        public void ChoosePerk(int perk)
        {
            if (!NeedsPerk) return;
            if (perk == 0) _bonus += 3; else _armor += 3;
            _index++;
            StartFight();
        }

        private int ApplySuit()
        {
            Card high = _player[0].Rank >= _player[1].Rank ? _player[0] : _player[1];
            switch (high.Suit)
            {
                case Suit.Hearts: PlayerHp = Math.Min(MaxPlayerHp, PlayerHp + 5); return 0;
                case Suit.Diamonds: return 4;
                case Suit.Spades: _shield = true; return 0;
                default: _poison = true; return 0;
            }
        }

        private void Damage(int hit) => PlayerHp = Math.Max(0, PlayerHp - hit);

        private void Finish(string text, bool poisonPending)
        {
            if (poisonPending)
            {
                EnemyHp = Math.Max(0, EnemyHp - 3);
                _poison = false;
                text += " Яд: −3 врагу.";
            }
            if (EnemyHp > 0) EnemyHp = Math.Min(Enemy.MaxHp, EnemyHp + Enemy.Heal);
            Message = text;
            if (PlayerHp == 0) Step = Step.Defeat;
            else if (EnemyHp == 0 && _index == Enemies.Length - 1) Step = Step.Victory;
            else Step = Step.HandOver;
        }

        private HandValue Evaluate(Card[] hole, int boardCount = 5)
        {
            var cards = new System.Collections.Generic.List<Card>(hole);
            for (int i = 0; i < boardCount; i++)
                if (i != Burnt) cards.Add(_board[i]);
            return HandEvaluator.Evaluate(cards.ToArray());
        }

        private void StartFight()
        {
            PlayerHp = MaxPlayerHp;
            EnemyHp = Enemies[_index].MaxHp;
            _swapUsed = _shield = _poison = false;
            Streak = 0;
            Energy = 1;
            Deal();
        }

        private void Deal()
        {
            _shift++;
            Card[] c = _source();
            Array.Copy(c, 0, _player, 0, 2);
            Array.Copy(c, 2, _enemy, 0, 2);
            Array.Copy(c, 4, _board, 0, 5);
            _spare = c[9];
            Step = Step.Preflop;
            Peeked = Fury = false;
            Energy = Math.Min(5, Energy + 1);
            if (Enemy.Trick == Trick.Steal) Energy--;
            Message = "Атакуйте сейчас (сильнее всего) или подождите.";
        }

        private static Func<Card[]> RandomSource()
        {
            var deck = new Deck();
            return () =>
            {
                deck.Shuffle();
                var cards = new Card[10];
                for (int i = 0; i < cards.Length; i++) cards[i] = deck.Next();
                return cards;
            };
        }
    }
}
