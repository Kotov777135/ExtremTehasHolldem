using System;
using System.Drawing;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>Духи времён года: внешний вид и реплики.</summary>
    public static class SpiritRenderer
    {
        public static readonly string[] Intro = { "Цветам пора расти. Уходи!", "Хочешь прохлады? Не выйдет!", "Всё опадёт. И твоя удача тоже.", "Всё замрёт. И твои карты тоже." };
        public static readonly string[] Hurt = { "Ой, мои лепестки!", "Эй! Горячее тут я!", "Мои листья!", "Трещина?! Не может быть!" };
        public static readonly string[] Taunt = { "Расцветаю!", "Жарко тебе?", "Шурш! Всё моё.", "Замерзай!" };
        public static readonly string[] Death = { "Ладно… уступаю лету.", "Закат… Осень ждёт тебя.", "Урожай собран. Зима близко.", "Таю… Год снова идёт!" };
        private static readonly Color[] Body = { Color.HotPink, Color.Orange, Color.Chocolate, Color.LightSkyBlue };

        private static readonly System.Collections.Generic.Dictionary<string, Image> Cache = new();

        /// <summary>PNG из ресурсов по имени; null, если его нет.</summary>
        public static Image Sprite(string name)
        {
            if (Cache.TryGetValue(name, out var image)) return image;
            var asm = typeof(SpiritRenderer).Assembly;
            foreach (var res in asm.GetManifestResourceNames())
                if (res.EndsWith("." + name + ".png")) image = Image.FromStream(asm.GetManifestResourceStream(res));
            return Cache[name] = image;
        }

        public static void Draw(Graphics g, int season, PointF center, long time, bool hurt, bool laugh, float dying)
        {
            var state = g.Save();
            g.TranslateTransform(center.X, center.Y + (float)Math.Sin(time / 300.0) * 5 + dying * 45);
            g.ScaleTransform(1 + dying * 0.6f, 1 - dying * 0.85f); // тает в лужу
            string pose = hurt || dying > 0 ? "hurt" : laugh ? "laugh" : "idle";
            if (Sprite($"spirit{season}_{pose}") is Image sprite)
            {
                g.DrawImage(sprite, -75, -75, 150, 150);
                g.Restore(state);
                return;
            }
            using (var body = new SolidBrush(hurt ? Color.White : Body[season]))
            {
                int rays = season == 0 ? 6 : season == 1 ? 12 : season == 2 ? 5 : 8;
                float size = season == 0 ? 36 : season == 1 ? 16 : season == 2 ? 40 : 12;
                for (int i = 0; i < rays; i++)
                {
                    double a = 2 * Math.PI * i / rays + (season == 1 ? time / 900.0 : 0);
                    g.FillEllipse(body, (float)Math.Cos(a) * 52 - size / 2, (float)Math.Sin(a) * 52 - size / 2, size, size);
                }
                g.FillEllipse(body, -45, -45, 90, 90);
            }
            using (var pen = new Pen(Color.Black, 4))
            {
                if (hurt || dying > 0)
                    foreach (int x in new[] { -18, 18 })
                    {
                        g.DrawLine(pen, x - 6, -18, x + 6, -6);
                        g.DrawLine(pen, x - 6, -6, x + 6, -18);
                    }
                else
                {
                    g.FillEllipse(Brushes.Black, -23, -18, 10, 13);
                    g.FillEllipse(Brushes.Black, 13, -18, 10, 13);
                }
                if (laugh) g.FillPie(Brushes.Black, -20, -5, 40, 34, 0, 180);
                else g.DrawArc(pen, -16, 10, 32, 18, hurt || dying > 0 ? 180 : 0, 180);
            }
            g.Restore(state);
        }
    }
}
