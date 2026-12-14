using System.Drawing;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>Финальная сцена: духи прощаются, времена года сменяют друг друга.</summary>
    public static class FinaleRenderer
    {
        public const int Length = 5500;

        private static readonly string[] Words =
        {
            "Весна: «Больше не спешу. Расцвету в свой черёд».",
            "Лето: «А я отдам свой жар урожаю».",
            "Осень: «Соберу плоды и раскрашу леса».",
            "Зима: «Укрою землю, пока не вернётся Весна»."
        };

        public static void Draw(Graphics g, long t, long now, Font font, Font big, string stats)
        {
            using var shade = new SolidBrush(Color.FromArgb(170, 0, 0, 0));
            for (int i = 0; i < 4; i++)
                SpiritRenderer.Draw(g, i, new PointF(165 + i * 190, 190), now + i * 600, false, true, 0);

            g.FillRectangle(shade, 100, 300, 700, 310);
            for (int i = 0; i < 4; i++)
                if (t > 600 + i * 1000) g.DrawString(Words[i], font, Brushes.White, 130, 312 + i * 34);

            if (t < Length - 700) return;
            g.DrawString("ГОД СНОВА ИДЁТ!", big, Brushes.Gold, 250, 450);
            g.DrawString(stats, font, Brushes.White, 130, 520);
            if (t >= Length) g.DrawString("Enter — сыграть снова", font, Brushes.Khaki, 350, 570);
        }
    }
}
