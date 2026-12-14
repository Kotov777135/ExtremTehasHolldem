using System;
using System.Text;

namespace ExtremeTexasHoldem.Game
{
    /// <summary>Категории покерных комбинаций (по возрастанию силы).</summary>
    public enum HandCategory : byte
    {
        HighCard = 0,      // Старшая карта
        Pair = 1,          // Пара
        TwoPair = 2,       // Две пары
        ThreeOfAKind = 3,  // Тройка (сет/трипс)
        Straight = 4,      // Стрит
        Flush = 5,         // Флеш
        FullHouse = 6,     // Фулл-хаус
        FourOfAKind = 7,   // Каре
        StraightFlush = 8, // Стрит-флеш
        RoyalFlush = 9     // Роял-флеш
    }

    /// <summary>
    /// Оценка руки: закодирована в одном long, чтобы сравнение было одним сравнением чисел.
    /// Биты 45+ : категория; далее до пяти кикеров (каждый — байт, значения 0..15).
    /// </summary>
    public readonly struct HandValue : IComparable<HandValue>
    {
        public readonly long Score;
        public readonly HandCategory Category;

        public HandValue(long score)
        {
            Score = score;
            Category = (HandCategory)(score >> 40);
        }

        public static readonly HandValue Empty = new HandValue(-1L);

        public bool IsValid => Score >= 0;

        public int CompareTo(HandValue other) => Score.CompareTo(other.Score);

        public override bool Equals(object obj) => obj is HandValue h && h.Score == Score;
        public override int GetHashCode() => Score.GetHashCode();

        public static bool operator >(HandValue a, HandValue b) => a.Score > b.Score;
        public static bool operator <(HandValue a, HandValue b) => a.Score < b.Score;
        public static bool operator >=(HandValue a, HandValue b) => a.Score >= b.Score;
        public static bool operator <=(HandValue a, HandValue b) => a.Score <= b.Score;
        public static bool operator ==(HandValue a, HandValue b) => a.Score == b.Score;
        public static bool operator !=(HandValue a, HandValue b) => a.Score != b.Score;

        /// <summary>Кикер по индексу (0 — старший).</summary>
        public byte Kicker(int i) => (byte)((Score >> (32 - 8 * i)) & 0xFF);
    }

    /// <summary>
    /// Оценщик покерных комбинаций: лучшая 5-карточная рука из 5..7 карт.
    /// Одна общая реализация для игры и точной проверки математики (MathCheck).
    /// </summary>
    public static class HandEvaluator
    {
        // Позиции битов маски рангов: ранг 2 -> бит 0, ..., ранг 14 (туз) -> бит 12,
        // плюс отдельный бит 13 для туза-как-младшей (колесо A-2-3-4-5).
        private const int WheelBit = 13;
        private const int RankMaskFull = 0x1FFF; // биты 0..12 + wheel

        /// <summary>Оценить лучшую 5-карточную комбинацию из данных карт (5..7 карт).</summary>
        public static HandValue Evaluate(Card[] cards, int count)
        {
            if (cards == null || count < 5 || count > 7)
                throw new ArgumentException("Нужно от 5 до 7 карт.");

            // Однопроходная статистика
            int[] rankCount = new int[15];        // 2..14
            int[] suitCount = new int[4];
            int[] suitRankMask = new int[4];      // маска рангов по каждой масти
            int rankMask = 0;

            for (int i = 0; i < count; i++)
            {
                int r = (int)cards[i].Rank;
                int s = (int)cards[i].Suit;
                rankCount[r]++;
                suitCount[s]++;
                suitRankMask[s] |= 1 << (r - 2);
                rankMask |= 1 << (r - 2);
            }

            // Флеш: единственная масть с >= 5 картами (при 7 картах двух таких быть не может)
            int flushSuit = -1;
            for (int s = 0; s < 4; s++)
                if (suitCount[s] >= 5) { flushSuit = s; break; }

            // Стрит-флеш / роял
            if (flushSuit >= 0)
            {
                int sfHigh = StraightHigh(suitRankMask[flushSuit]);
                if (sfHigh > 0)
                {
                    HandCategory cat = sfHigh == 14 ? HandCategory.RoyalFlush : HandCategory.StraightFlush;
                    return new HandValue(Encode(cat, sfHigh));
                }
            }

            // Структура рангов
            int quadsRank = 0, tripsHigh = 0, tripsLow = 0, pairHigh = 0, pairMid = 0, pairLow = 0;
            for (int r = 14; r >= 2; r--)
            {
                int c = rankCount[r];
                if (c == 4) quadsRank = quadsRank == 0 ? r : quadsRank;
                else if (c == 3)
                {
                    if (tripsHigh == 0) tripsHigh = r;
                    else if (tripsLow == 0) tripsLow = r;
                }
                else if (c == 2)
                {
                    if (pairHigh == 0) pairHigh = r;
                    else if (pairMid == 0) pairMid = r;
                    else if (pairLow == 0) pairLow = r;
                }
            }

            // Каре (старше любой другой структуры, кроме стрит-флеша)
            if (quadsRank != 0)
            {
                int kicker = HighestOther(rankCount, quadsRank, 1);
                return new HandValue(Encode(HandCategory.FourOfAKind, quadsRank, kicker));
            }

            // Фулл-хаус: две тройки, либо тройка + пара
            if (tripsHigh != 0 && (tripsLow != 0 || pairHigh != 0))
            {
                int pairPart = tripsLow != 0 ? tripsLow : pairHigh;
                return new HandValue(Encode(HandCategory.FullHouse, tripsHigh, pairPart));
            }

            // Флеш (не стрит-флеш): старше стрита
            if (flushSuit >= 0)
            {
                int m = suitRankMask[flushSuit];
                int k0 = TopRank(m, 0), k1 = TopRank(m, k0), k2 = TopRank(m, k1), k3 = TopRank(m, k2), k4 = TopRank(m, k3);
                return new HandValue(Encode(HandCategory.Flush, k0, k1, k2, k3, k4));
            }

            // Стрит (с учётом колеса A-2-3-4-5)
            int sHigh = StraightHigh(rankMask);
            if (sHigh > 0)
                return new HandValue(Encode(HandCategory.Straight, sHigh));

            if (tripsHigh != 0)
            {
                int k1 = HighestOther(rankCount, tripsHigh, 1);
                int k2 = HighestOther(rankCount, tripsHigh, k1);
                return new HandValue(Encode(HandCategory.ThreeOfAKind, tripsHigh, k1, k2));
            }

            if (pairMid != 0)
            {
                int kicker = HighestOther(rankCount, pairHigh, pairMid);
                return new HandValue(Encode(HandCategory.TwoPair, pairHigh, pairMid, kicker));
            }

            if (pairHigh != 0)
            {
                int k1 = HighestOther(rankCount, pairHigh, 1);
                int k2 = HighestOther(rankCount, pairHigh, k1);
                int k3 = HighestOther(rankCount, pairHigh, k2);
                return new HandValue(Encode(HandCategory.Pair, pairHigh, k1, k2, k3));
            }

            // Старшая карта: топ-5 рангов
            int h0 = TopRank(rankMask, 0), h1 = TopRank(rankMask, h0), h2 = TopRank(rankMask, h1),
                h3 = TopRank(rankMask, h2), h4 = TopRank(rankMask, h3);
            return new HandValue(Encode(HandCategory.HighCard, h0, h1, h2, h3, h4));
        }

        public static HandValue Evaluate(Card[] cards) => Evaluate(cards, cards.Length);

        /// <summary>Старшая карта стрита в маске рангов; 0 если стрита нет. Учитывает колесо (туз младший).</summary>
        private static int StraightHigh(int mask)
        {
            int m = mask;
            if ((m & (1 << 12)) != 0) m |= 1 << WheelBit;   // туз может играть как 1
            // окно из 5 подряд битов: высокие концы 14..5
            for (int high = 14; high >= 5; high--)
            {
                int need = 0;
                for (int r = high - 4; r <= high; r++)
                    need |= 1 << (r == 1 ? WheelBit : r - 2);
                if ((m & need) == need) return high;
            }
            return 0;
        }

        /// <summary>Старший ранг в маске, строго МЕНЬШЕ upperLimitExclusive (0 — без ограничения).</summary>
        private static int TopRank(int mask, int upperLimitExclusive)
        {
            int start = upperLimitExclusive <= 0 ? 14 : upperLimitExclusive - 1;
            for (int r = start; r >= 2; r--)
                if ((mask & (1 << (r - 2))) != 0) return r;
            return 0;
        }

        /// <summary>Старший ранг с ненулевым количеством, исключая exclude1 и exclude2.</summary>
        private static int HighestOther(int[] rankCount, int exclude1, int exclude2)
        {
            for (int r = 14; r >= 2; r--)
            {
                if (rankCount[r] == 0 || r == exclude1 || r == exclude2) continue;
                return r;
            }
            return 0;
        }

        private static long Encode(HandCategory cat, int k0, int k1 = 0, int k2 = 0, int k3 = 0, int k4 = 0)
        {
            long s = ((long)cat << 40)
                   | ((long)k0 << 32)
                   | ((long)k1 << 24)
                   | ((long)k2 << 16)
                   | ((long)k3 << 8)
                   | (long)k4;
            return s;
        }

        // ---------- Русские названия ----------

        private static readonly string[] RankNominative =
        {
            "", "", "двойка", "тройка", "четвёрка", "пятёрка", "шестёрка",
            "семёрка", "восьмёрка", "девятка", "десятка", "валет", "дама", "король", "туз"
        };

        private static readonly string[] RankPluralGenitive =
        {
            "", "", "двоек", "троек", "четвёрок", "пятёрок", "шестёрок",
            "семёрок", "восьмёрок", "девяток", "десяток", "валетов", "дам", "королей", "тузов"
        };

        private static readonly string[] RankAccusativePlural =
        {
            "", "", "двойки", "тройки", "четвёрки", "пятёрки", "шестёрки",
            "семёрки", "восьмёрки", "девятки", "десятки", "валеты", "дамы", "короли", "тузы"
        };

        private static string Capitalize(string s) =>
            string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        /// <summary>Краткое название комбинации ("Фулл-хаус", "Пара" ...).</summary>
        public static string CategoryName(HandCategory cat)
        {
            switch (cat)
            {
                case HandCategory.RoyalFlush: return "Роял-флеш";
                case HandCategory.StraightFlush: return "Стрит-флеш";
                case HandCategory.FourOfAKind: return "Каре";
                case HandCategory.FullHouse: return "Фулл-хаус";
                case HandCategory.Flush: return "Флеш";
                case HandCategory.Straight: return "Стрит";
                case HandCategory.ThreeOfAKind: return "Тройка";
                case HandCategory.TwoPair: return "Две пары";
                case HandCategory.Pair: return "Пара";
                default: return "Старшая карта";
            }
        }

        /// <summary>Человекочитаемое описание руки на русском ("Фулл-хаус: валеты и восьмёрки").</summary>
        public static string Describe(HandValue hand)
        {
            if (!hand.IsValid) return "";
            byte[] k = new byte[5];
            for (int i = 0; i < 5; i++) k[i] = hand.Kicker(i);

            switch (hand.Category)
            {
                case HandCategory.RoyalFlush:
                    return "Роял-флеш";
                case HandCategory.StraightFlush:
                    return "Стрит-флеш до " + RankNominative[k[0]];
                case HandCategory.FourOfAKind:
                    return "Каре " + RankPluralGenitive[k[0]] + " (" + k[0] + "-" + k[0] + "-" + k[0] + "-" + k[0] + ")";
                case HandCategory.FullHouse:
                    return "Фулл-хаус: три " + RankNominative[k[0]] + " и пара " + RankNominative[k[1]];
                case HandCategory.Flush:
                    return "Флеш, старшая — " + RankNominative[k[0]];
                case HandCategory.Straight:
                    return k[0] == 5
                        ? "Стрит (колесо: туз-двойка-тройка-четвёрка-пятёрка)"
                        : "Стрит до " + RankNominative[k[0]];
                case HandCategory.ThreeOfAKind:
                    return "Тройка " + RankPluralGenitive[k[0]];
                case HandCategory.TwoPair:
                    return "Две пары: " + RankNominative[k[0]] + " и " + RankNominative[k[1]];
                case HandCategory.Pair:
                    return "Пара " + RankPluralGenitive[k[0]];
                default:
                    return "Старшая карта — " + RankNominative[k[0]];
            }
        }
    }
}
