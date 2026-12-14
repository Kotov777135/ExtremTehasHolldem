using System;
using System.IO;
using System.Media;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>Короткие звуки, синтезированные в коде (файлы не нужны).</summary>
    public static class SoundFx
    {
        public enum Sfx { Deal, Hit, Hurt, Win, Perfect, Fail }

        private static readonly SoundPlayer[] Players =
        {
            Make(900, 300, 45, 0.8),    // щелчок карты
            Make(500, 90, 160, 0.4),    // удар по врагу
            Make(180, 60, 250, 0.3),    // урон по игроку
            Make(400, 1200, 300, 0.0),  // победа
            Make(700, 1800, 180, 0.0),  // идеальный удар
            Make(150, 100, 140, 0.1)    // нельзя или промах
        };

        public static void Play(Sfx sfx) => Players[(int)sfx].Play();

        private static SoundPlayer Make(double from, double to, int ms, double noise)
        {
            const int rate = 22050;
            int n = rate * ms / 1000;
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            w.Write("RIFF".ToCharArray()); w.Write(36 + n * 2);
            w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
            w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2);
            w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(n * 2);
            var random = new Random(1);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / n;
                phase += 2 * Math.PI * (from + (to - from) * t) / rate;
                double v = Math.Sin(phase) * (1 - noise) + (random.NextDouble() * 2 - 1) * noise;
                w.Write((short)(v * (1 - t) * 9000));
            }
            stream.Position = 0;
            var player = new SoundPlayer(stream);
            player.Load();
            return player;
        }
    }
}
