using System;

namespace ExtremeTexasHoldem.Game
{
    /// <summary>
    /// Колода из 52 карт с перемешиванием Фишера–Йетса.
    /// Поддерживает сид для воспроизводимых тестов.
    /// </summary>
    public sealed class Deck
    {
        private readonly Card[] _cards = new Card[52];
        private readonly Random _rng;
        private int _pos;

        public Deck() : this(new Random()) { }

        public Deck(int seed) : this(new Random(seed)) { }

        public Deck(Random rng)
        {
            _rng = rng ?? new Random();
            int i = 0;
            for (int s = 0; s < 4; s++)
                for (int r = 2; r <= 14; r++)
                    _cards[i++] = new Card((Rank)r, (Suit)s);
        }

        /// <summary>Перемешать и сбросить позицию раздачи.</summary>
        public void Shuffle()
        {
            // Фишер–Йетс
            for (int i = 51; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                Card tmp = _cards[i];
                _cards[i] = _cards[j];
                _cards[j] = tmp;
            }
            _pos = 0;
        }

        /// <summary>Взять следующую карту из колоды.</summary>
        public Card Next()
        {
            if (_pos >= 52) throw new InvalidOperationException("Колода пуста.");
            return _cards[_pos++];
        }

        /// <summary>Количество оставшихся карт.</summary>
        public int Remaining => 52 - _pos;
    }
}
