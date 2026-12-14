using System;

namespace ExtremeTexasHoldem.Game
{
    /// <summary>
    /// Таблицы выплат Extreme Texas Hold'em (Evolution).
    /// База игры совпадает с Ultimate Texas Hold'em:
    /// RTP анте 97,82 %, общий RTP 99,47 % (Wizard of Odds).
    /// Таблица Trips — та, что даёт RTP 96,50 % (как заявлено Evolution).
    /// </summary>
    public static class PayTables
    {
        /// <summary>Выплата ставки Анте+ (блайнд) по ПОБЕДЕ игрока (нетто, к 1).</summary>
        public static double BlindPayout(HandCategory cat)
        {
            switch (cat)
            {
                case HandCategory.RoyalFlush: return 500.0;
                case HandCategory.StraightFlush: return 50.0;
                case HandCategory.FourOfAKind: return 10.0;
                case HandCategory.FullHouse: return 3.0;
                case HandCategory.Flush: return 1.5;   // 3 к 2
                case HandCategory.Straight: return 1.0;
                default: return 0.0;                   // остальное — пуш (возвращается ставка)
            }
        }

        /// <summary>
        /// Выплата Trips по руке игрока независимо от дилера (нетто, к 1).
        /// Evolution: Роял 50, Стрит-флеш 40, Каре 30, Фулл-хаус 8, Флеш 7, Стрит 4, Тройка 3.
        /// </summary>
        public static double TripsPayout(HandCategory cat)
        {
            switch (cat)
            {
                case HandCategory.RoyalFlush: return 50.0;
                case HandCategory.StraightFlush: return 40.0;
                case HandCategory.FourOfAKind: return 30.0;
                case HandCategory.FullHouse: return 8.0;
                case HandCategory.Flush: return 7.0;
                case HandCategory.Straight: return 4.0;
                case HandCategory.ThreeOfAKind: return 3.0;
                default: return 0.0;
            }
        }

        /// <summary>Ставка Трипс выиграла? (тройка или лучше).</summary>
        public static bool TripsWins(HandCategory cat) => cat >= HandCategory.ThreeOfAKind;

        /// <summary>Ставка Анте+ выигрывает с выплатой по таблице? (стрит или лучше).</summary>
        public static bool BlindPaysBonus(HandCategory cat) => cat >= HandCategory.Straight;
    }
}
