using System;
using System.Collections.Generic;
using System.Drawing;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>Всплывающие надписи, искры и вспышки.</summary>
    public sealed class Effects
    {
        private sealed record Spark(PointF From, float Vx, float Vy, Color Color, long Born);

        private readonly List<Spark> _sparks = new();
        private readonly Random _rng = new();
        private string _text;
        private Color _textColor, _flash;
        private long _textAt, _flashAt;

        private static long Now => Environment.TickCount64;

        public void Say(string text, Color color) { _text = text; _textColor = color; _textAt = Now; }

        public void Flash(Color color) { _flash = color; _flashAt = Now; }

        public void Burst(PointF at, Color color, int count)
        {
            for (int i = 0; i < count; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2, speed = 80 + _rng.Next(220);
                _sparks.Add(new Spark(at, (float)(Math.Cos(a) * speed), (float)(Math.Sin(a) * speed), color, Now));
            }
        }

        public void Draw(Graphics g, Font font)
        {
            long flash = Now - _flashAt;
            if (flash < 250)
                using (var b = new SolidBrush(Color.FromArgb((int)(130 - flash / 2), _flash)))
                    g.FillRectangle(b, 0, 0, 900, 660);

            _sparks.RemoveAll(s => Now - s.Born > 900);
            foreach (var s in _sparks)
            {
                float age = (Now - s.Born) / 900f, size = 11 * (1 - age);
                using var b = new SolidBrush(s.Color);
                g.FillEllipse(b, s.From.X + s.Vx * age, s.From.Y + s.Vy * age + 180 * age * age, size, size);
            }

            long t = Now - _textAt;
            if (_text == null || t > 900) return;
            var state = g.Save();
            g.TranslateTransform(450, 362);
            float pop = 1 + Math.Max(0, 150 - t) / 200f;
            g.ScaleTransform(pop, pop);
            using var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            using var brush = new SolidBrush(_textColor);
            g.DrawString(_text, font, Brushes.Black, 3, 3, format);
            g.DrawString(_text, font, brush, 0, 0, format);
            g.Restore(state);
        }
    }
}
