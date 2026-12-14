using System;

namespace ExtremeTexasHoldem.Game
{
    /// <summary>Масть карты.</summary>
    public enum Suit
    {
        Clubs = 0,      // ♣ трефы
        Diamonds = 1,   // ♦ бубны
        Hearts = 2,     // ♥ червы
        Spades = 3      // ♠ пики
    }

    /// <summary>Достоинство карты (2..14, туз = 14).</summary>
    public enum Rank
    {
        Two = 2, Three, Four, Five, Six, Seven, Eight, Nine, Ten,
        Jack = 11, Queen = 12, King = 13, Ace = 14
    }

    /// <summary>Игральная карта.</summary>
    public readonly struct Card : IEquatable<Card>
    {
        public readonly Rank Rank;
        public readonly Suit Suit;

        public Card(Rank rank, Suit suit)
        {
            Rank = rank;
            Suit = suit;
        }

        /// <summary>Символ масти (♠♥♦♣).</summary>
        public char SuitGlyph
        {
            get
            {
                switch (Suit)
                {
                    case Suit.Clubs: return '\u2663';
                    case Suit.Diamonds: return '\u2666';
                    case Suit.Hearts: return '\u2665';
                    default: return '\u2660';
                }
            }
        }

        /// <summary>Краткая надпись: A, K, Q, J, 10, 9 ... 2.</summary>
        public string RankText
        {
            get
            {
                switch (Rank)
                {
                    case Rank.Ace: return "A";
                    case Rank.King: return "K";
                    case Rank.Queen: return "Q";
                    case Rank.Jack: return "J";
                    default: return ((int)Rank).ToString();
                }
            }
        }

        public bool IsRed => Suit == Suit.Hearts || Suit == Suit.Diamonds;

        public override string ToString() => RankText + SuitGlyph;

        public bool Equals(Card other) => Rank == other.Rank && Suit == other.Suit;
        public override bool Equals(object obj) => obj is Card c && Equals(c);
        public override int GetHashCode() => ((int)Rank << 4) | (int)Suit;
    }
}
