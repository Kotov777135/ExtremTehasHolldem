using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Reflection;
using ExtremeTexasHoldem.Game;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>Стиль колоды: классика Win7 или «Времена года».</summary>
    public enum DeckStyle
    {
        Classic,
        Seasons
    }

    /// <summary>
    /// Отрисовка карт. Лица берутся из PNG-ресурсов, встроенных в сборку:
    /// классическая колода извлечена из CardGames.dll Windows 7 (атлас
    /// HIGHLIGHTSHEET1.JPG), колода «Времена года» нарисована программно
    /// (♠ зима-снежинка, ♥ весна-цветок, ♦ лето-солнце, ♣ осень-лист).
    /// При отсутствии ресурсов — программная отрисовка GDI+.
    /// </summary>
    public static class CardRenderer
    {
        private static DeckStyle _deck = DeckStyle.Seasons;

        /// <summary>Текущий стиль колоды.</summary>
        public static DeckStyle Current => _deck;

        /// <summary>Переключить колоду (ресурсы перечитываются при следующей отрисовке).</summary>
        public static void SetDeck(DeckStyle style)
        {
            if (_deck == style && _images != null) return;
            _deck = style;
            if (_images != null)
            {
                foreach (var kv in _images)
                    kv.Value.Dispose();
                _images = null;
                _hasImages = false;
            }
        }

        private static readonly Color InkBlack = Color.FromArgb(28, 28, 30);
        private static readonly Color InkRed = Color.FromArgb(198, 30, 42);
        private static readonly Color EdgeColor = Color.FromArgb(154, 154, 154);

        private static Font _indexFont;
        private static Font _pipFont;
        private static StringFormat _centerFormat;
        private static Dictionary<string, Image> _images;
        private static bool _hasImages;

        private static void EnsureFonts()
        {
            if (_indexFont == null)
            {
                _indexFont = new Font("Segoe UI", 13f, FontStyle.Bold, GraphicsUnit.Point);
                _pipFont = new Font("Segoe UI Symbol", 12f, FontStyle.Regular, GraphicsUnit.Point);
                _centerFormat = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
            }
            // вызывается при каждой отрисовке: подхватывает перезагрузку после SetDeck
            LoadImages();
        }

        private static void LoadImages()
        {
            if (_images != null) return;
            _images = new Dictionary<string, Image>();
            try
            {
                // маркер папки текущей колоды: Resources.Cards.* или Resources.CardsSeasons.*
                string marker = _deck == DeckStyle.Seasons ? ".CardsSeasons." : ".Cards.";
                var asm = Assembly.GetExecutingAssembly();
                foreach (var name in asm.GetManifestResourceNames()
                    .Where(n => n.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    using (var s = asm.GetManifestResourceStream(name))
                    {
                        if (s == null) continue;
                        var img = Image.FromStream(s);
                        // ключ — имя файла: "...Cards.10H.png" -> "10H.png"
                        int i = name.IndexOf(marker, StringComparison.OrdinalIgnoreCase) + marker.Length;
                        string key = name.Substring(i);
                        _images[key.ToLowerInvariant()] = img;
                    }
                }
            }
            catch { }
            _hasImages = _images.Count > 0;
        }

        private static string KeyOf(Card card)
        {
            string suit = card.Suit == Suit.Spades ? "S"
                        : card.Suit == Suit.Hearts ? "H"
                        : card.Suit == Suit.Diamonds ? "D" : "C";
            return (card.RankText + suit + ".png").ToLowerInvariant();
        }

        /// <summary>Стандартный пропорциональный размер карты в стиле Win7 (71×96), увеличенный в 1.5 раза.</summary>
        public static Size StandardSize => new Size(106, 144);

        /// <summary>Путь со скруглением углов карты.</summary>
        private static GraphicsPath CardPath(Rectangle r)
        {
            int radius = Math.Max(6, r.Width / 9);
            var p = new GraphicsPath();
            int d = radius * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Нарисовать открытую карту.</summary>
        public static void DrawFace(Graphics g, Rectangle rect, Card card)
        {
            EnsureFonts();
            using (var path = CardPath(rect))
            using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
            {
                g.FillPath(shadow, path);
            }

            if (_hasImages && _images.TryGetValue(KeyOf(card), out Image img))
            {
                // PNG уже содержит скруглённые углы (альфа)
                g.DrawImage(img, rect);
                using (var pen = new Pen(Color.FromArgb(120, EdgeColor), 1f))
                using (var path = CardPath(rect))
                    g.DrawPath(pen, path);
                return;
            }

            // Программная отрисовка (резерв)
            using (var path = CardPath(rect))
            {
                using (var body = new LinearGradientBrush(rect, Color.White, Color.FromArgb(240, 240, 242), 90f))
                    g.FillPath(body, path);
                using (var pen = new Pen(EdgeColor, 1f))
                    g.DrawPath(pen, path);
            }
            rect.Inflate(-1, -1);
            Color ink = card.IsRed ? InkRed : InkBlack;
            DrawCorner(g, rect, card, ink, flipped: false);
            DrawCorner(g, rect, card, ink, flipped: true);
            DrawCenter(g, rect, card, ink);
        }

        private static void DrawCorner(Graphics g, Rectangle rect, Card card, Color ink, bool flipped)
        {
            string rank = card.RankText;
            var state = g.Save();
            var cx = flipped ? rect.Right - 3 : rect.Left + 3;
            var cy = flipped ? rect.Bottom - 3 : rect.Top + 3;
            g.TranslateTransform(cx, cy);
            if (flipped) g.RotateTransform(180f);

            int w = (int)Math.Round(rect.Width * 0.34f);
            using (var f = new Font("Segoe UI", Math.Max(9f, rect.Height * 0.13f), FontStyle.Bold, GraphicsUnit.Pixel))
            using (var brush = new SolidBrush(ink))
            {
                g.DrawString(rank, f, brush, w / 2f, rect.Height * 0.10f, _centerFormat);
                string suit = card.SuitGlyph.ToString();
                using (var sf = new Font("Segoe UI Symbol", Math.Max(9f, rect.Height * 0.115f), FontStyle.Regular, GraphicsUnit.Pixel))
                    g.DrawString(suit, sf, brush, w / 2f, rect.Height * 0.235f, _centerFormat);
            }
            g.Restore(state);
        }

        // Классическая раскладка пипсов (резервная отрисовка)
        private static readonly float[][] PipLayout = BuildPips();

        private static float[][] BuildPips()
        {
            return new float[][]
            {
                new float[]{ 1, 0.0f, 0 }, new float[]{ 1, 1.0f, 1 },                                   // 2
                new float[]{ 1, 0.0f, 0 }, new float[]{ 1, 0.5f, 0 }, new float[]{ 1, 1.0f, 1 },        // 3
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 },
                new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },                                   // 4
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 1, 0.5f, 0 },
                new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },                                   // 5
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 0, 0.5f, 0 },
                new float[]{ 2, 0.5f, 0 }, new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },        // 6
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 1, 0.25f, 0 },
                new float[]{ 0, 0.5f, 0 }, new float[]{ 2, 0.5f, 0 },
                new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },                                   // 7
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 1, 0.25f, 0 },
                new float[]{ 0, 0.5f, 0 }, new float[]{ 2, 0.5f, 0 }, new float[]{ 1, 0.75f, 1 },
                new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },                                   // 8
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 0, 0.33f, 0 },
                new float[]{ 2, 0.33f, 0 }, new float[]{ 1, 0.5f, 0 }, new float[]{ 0, 0.67f, 1 },
                new float[]{ 2, 0.67f, 1 }, new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },       // 9
                new float[]{ 0, 0.0f, 0 }, new float[]{ 2, 0.0f, 0 }, new float[]{ 1, 0.25f, 0 },
                new float[]{ 0, 0.33f, 0 }, new float[]{ 2, 0.33f, 0 }, new float[]{ 0, 0.67f, 1 },
                new float[]{ 2, 0.67f, 1 }, new float[]{ 1, 0.75f, 1 },
                new float[]{ 0, 1.0f, 1 }, new float[]{ 2, 1.0f, 1 },                                   // 10
            };
        }

        private static readonly int[] PipCountByRank = { 0, 0, 2, 3, 4, 5, 6, 7, 8, 9, 10, 0, 0, 0, 1 };

        private static void DrawCenter(Graphics g, Rectangle rect, Card card, Color ink)
        {
            using (var brush = new SolidBrush(ink))
            {
                if (card.Rank == Rank.Ace)
                {
                    DrawPip(g, rect, 1, 0.5f, false, card.SuitGlyph, brush, rect.Width * 0.42f);
                    return;
                }

                if (card.Rank >= Rank.Jack)
                {
                    float fontSize = rect.Height * 0.42f;
                    using (var f = new Font("Georgia", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
                        g.DrawString(card.RankText, f, brush, rect.Left + rect.Width * 0.52f,
                                     rect.Top + rect.Height * 0.44f, _centerFormat);
                    string suit = card.SuitGlyph.ToString();
                    float s = rect.Width * 0.34f;
                    using (var sf = new Font("Segoe UI Symbol", s, FontStyle.Regular, GraphicsUnit.Pixel))
                        g.DrawString(suit, sf, brush, rect.Left + rect.Width * 0.52f,
                                     rect.Top + rect.Height * 0.72f, _centerFormat);
                    return;
                }

                int count = PipCountByRank[(int)card.Rank];
                int start = StartIndexByRank((int)card.Rank);
                float px = rect.Width * 0.20f;
                for (int i = 0; i < count; i++)
                {
                    var spec = PipLayout[start + i];
                    DrawPip(g, rect, (int)spec[0], spec[1], spec[2] != 0, card.SuitGlyph, brush, px);
                }
            }
        }

        private static int StartIndexByRank(int rank)
        {
            int idx = 0;
            for (int r = 2; r < rank; r++)
                idx += PipCountByRank[r];
            return idx;
        }

        private static void DrawPip(Graphics g, Rectangle rect, int col, float rowF, bool flip,
                                    char glyph, Brush brush, float size)
        {
            float x = col == 0 ? rect.Left + rect.Width * 0.30f
                    : col == 1 ? rect.Left + rect.Width * 0.52f
                    : rect.Left + rect.Width * 0.74f;
            float y = rect.Top + rect.Height * (0.16f + rowF * 0.72f);

            var state = g.Save();
            if (flip)
            {
                g.TranslateTransform(x, y);
                g.RotateTransform(180f);
                g.TranslateTransform(-x, -y);
            }
            using (var f = new Font("Segoe UI Symbol", size, FontStyle.Regular, GraphicsUnit.Pixel))
                g.DrawString(glyph.ToString(), f, brush, x, y, _centerFormat);
            g.Restore(state);
        }

        /// <summary>Нарисовать рубашку карты (красная классическая из CardGames.dll Win7).</summary>
        public static void DrawBack(Graphics g, Rectangle rect)
        {
            using (var path = CardPath(rect))
            using (var shadow = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                g.FillPath(shadow, path);

            if (_hasImages && _images.TryGetValue("back.png", out Image img))
            {
                g.DrawImage(img, rect);
                using (var pen = new Pen(Color.FromArgb(120, EdgeColor), 1f))
                using (var path = CardPath(rect))
                    g.DrawPath(pen, path);
                return;
            }

            // Резерв: синяя программная рубашка
            using (var path = CardPath(rect))
            using (var body = new SolidBrush(Color.White))
                g.FillPath(body, path);

            Rectangle inner = Rectangle.Inflate(rect, -5, -5);
            using (var innerPath = CardPath(inner))
            {
                using (var blue = new LinearGradientBrush(inner,
                    Color.FromArgb(38, 84, 168), Color.FromArgb(22, 52, 116), 45f))
                    g.FillPath(blue, innerPath);
                g.SetClip(innerPath);
                using (var pen = new Pen(Color.FromArgb(96, 128, 196), 1f))
                {
                    for (int i = -inner.Height; i < inner.Width; i += 7)
                    {
                        g.DrawLine(pen, inner.Left + i, inner.Bottom, inner.Left + i + inner.Height, inner.Top);
                        g.DrawLine(pen, inner.Left + i, inner.Top, inner.Left + i + inner.Height, inner.Bottom);
                    }
                }
                using (var pen = new Pen(Color.White, 2f))
                {
                    float cx = inner.Left + inner.Width / 2f, cy = inner.Top + inner.Height / 2f;
                    float s = Math.Min(inner.Width, inner.Height) * 0.28f;
                    g.DrawPolygon(pen, new[]
                    {
                        new PointF(cx, cy - s), new PointF(cx + s * 0.7f, cy),
                        new PointF(cx, cy + s), new PointF(cx - s * 0.7f, cy)
                    });
                }
                g.ResetClip();
            }
            using (var pen = new Pen(EdgeColor, 1f))
            using (var path = CardPath(rect))
                g.DrawPath(pen, path);
        }

        /// <summary>Нарисовать «пустое место» для карты (силуэт).</summary>
        public static void DrawSlot(Graphics g, Rectangle rect)
        {
            using (var path = CardPath(rect))
            using (var fill = new SolidBrush(Color.FromArgb(28, 0, 0, 0)))
            using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255), 1f))
            {
                g.FillPath(fill, path);
                g.DrawPath(pen, path);
            }
        }
    }
}
