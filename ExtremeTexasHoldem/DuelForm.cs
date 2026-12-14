using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ExtremeTexasHoldem.Game;

namespace ExtremeTexasHoldem.UI
{
    public sealed class DuelForm : Form
    {
        private const string Help =
            "Времена года перепутались! Победите четырёх духов.\n\n" +
            "Одна карта врага открыта: решайте, бить сразу или ждать.\n" +
            "Чем раньше атака, тем сильнее удар. Победы подряд дают +3 урона.\n\n" +
            "Масть вашей старшей карты при победе:\n" +
            "♥ лечит 5   ♦ +4 урона   ♠ щит 5   ♣ яд 3\n\n" +
            "Метки на общих картах достаются победителю раздачи:\nпламя +4 урона, капля лечит 4, молния +1 энергия\n\n" +
            "Enter — прицелиться, ещё раз — удар (центр: +5 и блок 4, край: урон вдвое меньше)\nEnter во время анимации — пропустить\nПробел — ждать (в конце — отступить)\n" +
            "Q, W, E — способности за энергию (+1 за раздачу)\n1, 2 — заменить свою карту (раз за бой) или выбрать награду\n" +
            "Esc — пауза   Q в паузе — выход\n\nEnter — играть";

        private static readonly Color[] Seasons =
            { Color.FromArgb(40, 110, 60), Color.FromArgb(150, 95, 25), Color.FromArgb(120, 60, 30), Color.FromArgb(35, 65, 110) };

        private readonly Duel _duel = new Duel();
        private readonly Font _font = new Font("Segoe UI", 16f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly Font _big = new Font("Segoe UI", 40f, FontStyle.Bold, GraphicsUnit.Pixel);
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 15 };

        // Слоты: 0-1 враг, 2-3 игрок, 4-8 общие карты
        private readonly long[] _born = new long[9], _flip = new long[9];
        private readonly bool[] _face = new bool[9], _landed = new bool[9];
        private long _hitAt, _aimAt;
        private bool _aiming;
        private int _perk;
        private long _finaleAt, _fireworkAt;
        private readonly Effects _fx = new Effects();
        private string _line = "";

        private double Marker => Math.Abs((Now - _aimAt) / (750.0 - _season * 100) % 2 - 1);
        private int _enemyHit, _playerHit, _season;
        private bool _impactPending, _paused = true;
        private float _enemyBar, _playerBar;

        private static long Now => Environment.TickCount64;

        public DuelForm()
        {
            Text = "Дуэль времён года";
            Rectangle screen = Screen.PrimaryScreen.WorkingArea;
            float k = Math.Min(1.5f, Math.Min((screen.Width - 40f) / 900, (screen.Height - 60f) / 660));
            ClientSize = new Size((int)(900 * k), (int)(660 * k));
            ResizeRedraw = true;
            StartPosition = FormStartPosition.CenterScreen;
            DoubleBuffered = true;
            _timer.Tick += (s, e) => Step_();
        }

        private void Step_()
        {
            if (_duel.Step == Game.Step.Victory && _finaleAt == 0 && Now > _hitAt + 1800) _finaleAt = Now;
            if (_finaleAt > 0 && Now > _fireworkAt)
            {
                _fireworkAt = Now + 350;
                var colors = new[] { Color.HotPink, Color.Gold, Color.LightSkyBlue };
                _fx.Burst(new PointF(100 + Now % 700, 60 + Now % 170), colors[Now / 350 % 3], 40);
            }
            for (int i = 0; i < 9; i++)
                if (!_landed[i] && Now >= _born[i]) { _landed[i] = true; SoundFx.Play(SoundFx.Sfx.Deal); }
            if (_impactPending && Now >= _hitAt)
            {
                _impactPending = false;
                if (_enemyHit > 0) _fx.Burst(new PointF(170, 135), Color.Gold, 15 + _enemyHit);
                if (_playerHit > 0) { _fx.Burst(new PointF(450, 450), Color.OrangeRed, 15 + _playerHit); _fx.Flash(Color.Red); }
                if (_duel.NeedsPerk || _duel.Step == Game.Step.Victory) SoundFx.Play(SoundFx.Sfx.Win);
                else if (_playerHit > 0) SoundFx.Play(SoundFx.Sfx.Hurt);
                else if (_enemyHit > 0) SoundFx.Play(SoundFx.Sfx.Hit);
            }
            if (Now >= _hitAt)
            {
                _enemyBar += (_duel.EnemyHp - _enemyBar) * 0.12f;
                _playerBar += (_duel.PlayerHp - _playerBar) * 0.12f;
            }
            Invalidate();
        }

        private void NewDeal()
        {
            _season = Array.IndexOf(new[] { "Весна", "Лето", "Осень", "Зима" }, _duel.Enemy.Name);
            _enemyHit = _playerHit = 0;
            for (int i = 0; i < 9; i++) Throw(i, i * 90);
            if (_duel.EnemyHp == _duel.Enemy.MaxHp) _line = SpiritRenderer.Intro[_season];
        }

        private void Throw(int slot, int delay)
        {
            _born[slot] = Now + delay;
            _face[slot] = _landed[slot] = false;
        }

        private void Sync(int delay)
        {
            for (int i = 0; i < 9; i++)
            {
                bool face = i == 0 || i == 2 || i == 3 || (i == 1 ? !_duel.IsDeciding || _duel.Peeked : i - 4 < _duel.BoardCount);
                if (face == _face[i]) continue;
                _face[i] = face;
                _flip[i] = Math.Max(Now, _born[i] + 220) + delay;
                delay += 90;
            }
        }

        private void Play(Action action)
        {
            int enemy = _duel.EnemyHp, player = _duel.PlayerHp;
            action();
            _enemyHit = Math.Max(0, enemy - _duel.EnemyHp);
            _playerHit = Math.Max(0, player - _duel.PlayerHp);
            if (_duel.NeedsPerk || _duel.Step == Game.Step.Victory) _line = SpiritRenderer.Death[_season];
            else if (_enemyHit > 0) _line = SpiritRenderer.Hurt[_season];
            else if (_playerHit > 0) _line = SpiritRenderer.Taunt[_season];
            Sync(0);
            _hitAt = Now + 600;
            _impactPending = true;
        }

        private void Restart(Action action)
        {
            action();
            NewDeal();
            Sync(100);
            _hitAt = Now + 1200;
            _impactPending = false;
        }

        private void UseAbility(Ability ability, string shout, Color color)
        {
            if (!_duel.CanUse(ability))
            {
                _fx.Say("Сейчас нельзя", Color.Silver);
                SoundFx.Play(SoundFx.Sfx.Fail);
                return;
            }
            _duel.Use(ability);
            _fx.Say(shout, color);
            _fx.Burst(new PointF(610, 405 + (int)ability * 46), color, 25);
            SoundFx.Play(SoundFx.Sfx.Perfect);
            Sync(0);
        }

        private void Choose(int perk)
        {
            _perk = 0;
            Restart(() => _duel.ChoosePerk(perk));
        }

        private static readonly string[] Story =
        {
            "Кто-то перетасовал колоду года. Цветы снова растут!",
            "Без весны я палило без остановки. Теперь созреет урожай.",
            "Я ждала своей очереди целый год. Листья могут падать.",
            ""
        };

        private void DrawPerks(Graphics g)
        {
            g.FillRectangle(Brushes.Black, 180, 342, 540, 34);
            g.DrawString(Story[_season], _font, Brushes.White, 190, 348);
            string[] names = { "1: Сила, +3 урона", "2: Броня, −3 по вам" };
            for (int i = 0; i < 2; i++)
            {
                var card = new Rectangle(230 + i * 240, i == _perk ? 175 : 188, 200, 150);
                if (i == _perk)
                    using (var glow = new Pen(Color.Gold, 8))
                        g.DrawRectangle(glow, Rectangle.Inflate(card, 5, 5));
                if (SpiritRenderer.Sprite("perk" + i) is Image art) g.DrawImage(art, card);
                else g.FillRectangle(Brushes.Gainsboro, card);
                g.DrawString(names[i], _font, Brushes.Black, card.X + 24, card.Y + 112);
            }
        }

        private void Skip()
        {
            for (int i = 0; i < 9; i++)
            {
                _born[i] = _flip[i] = Now - 1000;
                _landed[i] = true;
            }
            _hitAt = Now;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape) { _paused = !_paused; _timer.Enabled = !_paused; }
            else if (_paused)
            {
                if (key == Keys.Q) Close();
                else if (key == Keys.Enter)
                {
                    _paused = false;
                    if (_born[0] == 0) { _enemyBar = _duel.EnemyHp; _playerBar = _duel.PlayerHp; NewDeal(); Sync(100); _hitAt = Now + 1200; }
                    _aiming = false;
                    _timer.Start();
                }
            }
            else if (Now < _hitAt) { if (key == Keys.Enter) Skip(); return true; }
            else if (_aiming)
            {
                if (key != Keys.Enter) return true;
                _aiming = false;
                Strike strike = Duel.Judge(Marker);
                Play(() => _duel.Attack(strike));
                if (strike == Strike.Perfect) { _fx.Say("ИДЕАЛЬНО!", Color.Lime); _fx.Flash(Color.White); SoundFx.Play(SoundFx.Sfx.Perfect); }
                else if (strike == Strike.Weak) { _fx.Say("СМАЗАНО…", Color.Silver); SoundFx.Play(SoundFx.Sfx.Fail); }
                else _fx.Say("УДАР!", Color.Gold);
            }
            else if (_duel.Step == Game.Step.Victory)
            {
                if (key != Keys.Enter) return true;
                if (_finaleAt == 0) _finaleAt = Now;
                else if (Now - _finaleAt < FinaleRenderer.Length) _finaleAt = Now - FinaleRenderer.Length;
                else { _finaleAt = 0; Restart(_duel.Continue); }
            }
            else if (_duel.NeedsPerk)
            {
                if (key == Keys.Left) _perk = 0;
                else if (key == Keys.Right) _perk = 1;
                else if (key == Keys.D1 || key == Keys.NumPad1) Choose(0);
                else if (key == Keys.D2 || key == Keys.NumPad2) Choose(1);
                else if (key == Keys.Enter) Choose(_perk);
            }
            else if (key == Keys.Enter)
            {
                if (_duel.IsDeciding) { _aiming = true; _aimAt = Now; }
                else Restart(_duel.Continue);
            }
            else if (key == Keys.Space && _duel.IsDeciding) Play(_duel.Wait);
            else if (key == Keys.Q) UseAbility(Ability.Peek, "ВЗГЛЯД!", Color.Violet);
            else if (key == Keys.W) UseAbility(Ability.Fury, "ЯРОСТЬ ×2!", Color.OrangeRed);
            else if (key == Keys.E) UseAbility(Ability.Heal, "+10 ЗДОРОВЬЯ", Color.LightGreen);
            else if ((key == Keys.D1 || key == Keys.D2) && _duel.CanSwap)
            {
                int i = key == Keys.D1 ? 0 : 1;
                _duel.Swap(i);
                Throw(2 + i, 0);
                Sync(0);
            }
            else return base.ProcessCmdKey(ref msg, key);
            Invalidate();
            return true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(Seasons[_season]);
            float scale = Math.Min(ClientSize.Width / 900f, ClientSize.Height / 660f);
            g.TranslateTransform((ClientSize.Width - 900 * scale) / 2, (ClientSize.Height - 660 * scale) / 2);
            g.ScaleTransform(scale, scale);
            g.SetClip(new Rectangle(0, 0, 900, 660));
            if (Background(_season) is Image back) g.DrawImage(back, 0, 0, 900, 660);
            DrawWeather(g);
            if (_paused) { g.DrawString(Help, _font, Brushes.White, 60, 50); return; }

            long since = Now - _hitAt;
            bool shown = since >= 0;
            if (shown && since < 300 && _enemyHit + _playerHit > 0)
                g.TranslateTransform((float)Math.Sin(since / 15.0) * 10 * (1 - since / 300f), 0);

            if (_finaleAt > 0)
            {
                int season = (int)((Now - _finaleAt) / 2500 % 4);
                if (Background(season) is Image scene) g.DrawImage(scene, 0, 0, 900, 660);
                string stats = $"Раздач: {_duel.Hands}   Лучшая серия: {_duel.BestStreak}   Идеальных ударов: {_duel.Perfects}";
                FinaleRenderer.Draw(g, Now - _finaleAt, Now, _font, _big, stats);
                _fx.Draw(g, _big);
                return;
            }

            CardRenderer.DrawBack(g, new Rectangle(new Point(780, 40), CardRenderer.StandardSize));
            for (int i = 0; i < 9; i++) DrawSlot(g, i);

            Bar(g, _enemyBar, _duel.Enemy.MaxHp, 10, $"{_duel.Enemy.Name}: {_duel.Enemy.Rule}");
            Bar(g, _playerBar, Duel.MaxPlayerHp, 535, $"Вы   серия побед: {(shown ? _duel.Streak : 0)}");

            if (shown && since < 1000)
            {
                float rise = since / 20f;
                if (_enemyHit > 0) g.DrawString("−" + _enemyHit, _big, Brushes.Gold, 235, 120 - rise);
                if (_playerHit > 0) g.DrawString("−" + _playerHit, _big, Brushes.OrangeRed, 600, 440 - rise);
            }
            float dying = shown && (_duel.NeedsPerk || _duel.Step == Game.Step.Victory) ? Math.Min(1f, since / 1200f) : 0;
            bool hurt = shown && since < 500 && _enemyHit > 0;
            bool laugh = shown && since < 900 && _playerHit > 0;
            SpiritRenderer.Draw(g, _season, new PointF(170, 135), Now, hurt, laugh, dying);

            DrawAbilities(g);
            if (shown && _duel.HandName != "")
                g.DrawString("У вас: " + _duel.HandName, _font, Brushes.Gold, new RectangleF(20, 430, 300, 90));
            _fx.Draw(g, _big);
            if (!shown) return;
            using (var shade = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                g.FillRectangle(shade, 10, 588, 880, 64);
            g.FillRectangle(Brushes.White, 572, 110, 196, 90);
            g.DrawString(_line, _font, Brushes.Black, new RectangleF(578, 118, 186, 78));
            if (_aiming)
            {
                g.FillRectangle(Brushes.Black, 250, 360, 400, 14);
                g.FillRectangle(Brushes.Goldenrod, 350, 360, 200, 14);
                g.FillRectangle(Brushes.LimeGreen, 418, 360, 64, 14);
                g.FillRectangle(Brushes.White, 247 + (int)(400 * Marker), 355, 6, 24);
            }
            if (_duel.NeedsPerk) DrawPerks(g);
            g.DrawString(_duel.Message, _font, Brushes.White, 20, 596);
            g.DrawString(Hint(), _font, Brushes.Khaki, 20, 624);
        }

        private readonly Image[] _backs = new Image[4];

        private Image Background(int i)
        {
            if (_backs[i] != null) return _backs[i];
            var asm = typeof(DuelForm).Assembly;
            string name = asm.GetManifestResourceNames().FirstOrDefault(n => n.EndsWith($".bg{i}.png"));
            return name == null ? null : _backs[i] = Image.FromStream(asm.GetManifestResourceStream(name));
        }

        /// <summary>Лепестки весной, искры летом, снег зимой.</summary>
        private void DrawWeather(Graphics g)
        {
            Color color = new[] { Color.Pink, Color.Gold, Color.OrangeRed, Color.White }[_season];
            using var brush = new SolidBrush(Color.FromArgb(170, color));
            double t = Now % 1000000 / 1000.0;
            for (int i = 0; i < 45; i++)
            {
                double fall = (i * 53 + t * (25 + i % 4 * 12)) % 640;
                double y = _season == 1 ? 640 - fall : fall;
                double x = (i * 97 + Math.Sin(t + i) * 30 + 900) % 900;
                g.FillEllipse(brush, (float)x, (float)y, 4 + i % 4, _season == 0 ? 3 : 4 + i % 4);
            }
        }

        private void DrawAbilities(Graphics g)
        {
            string[] text = { "Q  Взгляд: карта врага", "W  Ярость: урон ×2", "E  Росток: +10 здоровья" };
            for (int i = 0; i < 3; i++)
            {
                var a = (Ability)i;
                var r = new Rectangle(600, 385 + i * 46, 290, 40);
                bool active = (a == Ability.Peek && _duel.Peeked) || (a == Ability.Fury && _duel.Fury);
                bool frozen = _duel.Frozen == a;
                Color fill = frozen ? Color.SteelBlue : active ? Color.OrangeRed : _duel.CanUse(a) ? Color.FromArgb(60, 44, 110) : Color.FromArgb(70, 70, 70);
                using (var brush = new SolidBrush(Color.FromArgb(225, fill))) g.FillRectangle(brush, r);
                g.DrawRectangle(Pens.Gold, r);
                g.DrawString(frozen ? "Заморожено морозом" : $"{text[i]} ({Duel.Cost(a)})", _font, Brushes.White, r.X + 8, r.Y + 8);
            }
            for (int i = 0; i < 5; i++)
                g.FillEllipse(i < _duel.Energy ? Brushes.Cyan : Brushes.DimGray, 610 + i * 28, 530, 20, 20);
        }

        private void DrawSlot(Graphics g, int i)
        {
            if (Now < _born[i]) return;
            Point to = i < 2 ? new Point(337 + i * 118, 40)
                     : i < 4 ? new Point(337 + (i - 2) * 118, 380)
                     : new Point(160 + (i - 4) * 118, 210);
            float p = Math.Min(1f, (Now - _born[i]) / 220f);
            p = 1 - (1 - p) * (1 - p);
            var r = new Rectangle((int)(780 + (to.X - 780) * p), (int)(40 + (to.Y - 40) * p), 106, 144);

            bool face = _face[i];
            float q = (Now - _flip[i]) / 200f;
            if (q < 0.5f) face = false;
            if (q > 0 && q < 1)
            {
                int width = Math.Max(14, (int)(106 * Math.Abs(1 - 2 * q)));
                r = new Rectangle(r.X + (106 - width) / 2, r.Y, width, 144);
            }
            if (!face) { CardRenderer.DrawBack(g, r); return; }
            Card card = i < 2 ? _duel.EnemyCard(i) : i < 4 ? _duel.PlayerCard(i - 2) : _duel.BoardCard(i - 4);
            CardRenderer.DrawFace(g, r, card);
            if (q >= 1) DrawExtras(g, i, r);
        }

        /// <summary>Метки, лоза и ожог поверх открытой карты.</summary>
        private void DrawExtras(Graphics g, int slot, Rectangle r)
        {
            if (slot == 2 + _duel.Vine && slot >= 2 && slot < 4)
                using (var vine = new Pen(Color.ForestGreen, 7))
                {
                    g.DrawBezier(vine, r.Left, r.Top + 40, r.Right, r.Top + 50, r.Left, r.Top + 90, r.Right, r.Top + 105);
                }
            if (slot < 4) return;
            if (slot - 4 == _duel.Burnt)
            {
                using var ash = new SolidBrush(Color.FromArgb(190, 40, 20, 10));
                g.FillRectangle(ash, r);
                g.DrawString("Сгорела", _font, Brushes.Orange, r.X + 18, r.Y + 60);
                return;
            }
            Mark mark = _duel.MarkOf(slot - 4);
            if (mark == Mark.None) return;
            if (SpiritRenderer.Sprite("mark" + (int)mark) is Image icon)
            {
                g.DrawImage(icon, r.Right - 34, r.Y - 8, 36, 36);
                return;
            }
            Brush color = mark == Mark.Fire ? Brushes.OrangeRed : mark == Mark.Drop ? Brushes.DodgerBlue : Brushes.Gold;
            float pulse = (float)Math.Sin(Now / 180.0) * 2;
            g.FillEllipse(color, r.Right - 34 - pulse, r.Y - 8 - pulse, 34 + pulse * 2, 34 + pulse * 2);
            g.DrawString(mark == Mark.Fire ? "О" : mark == Mark.Drop ? "К" : "И", _font, Brushes.White, r.Right - 25, r.Y - 2);
        }

        private void Bar(Graphics g, float hp, int max, int y, string title)
        {
            g.DrawString(title, _font, Brushes.White, 20, y);
            g.FillRectangle(Brushes.Black, 20, y + 26, 200, 14);
            g.FillRectangle(Brushes.Crimson, 20, y + 26, 200 * Math.Max(0, hp) / max, 14);
            g.DrawString($"{(int)Math.Round(hp)}/{max}", _font, Brushes.White, 228, y + 20);
        }

        private string Hint()
        {
            if (_duel.NeedsPerk) return "Враг повержен! Выберите награду: ← → и Enter (или 1 / 2)";
            if (_duel.Step == Game.Step.Defeat) return "Поражение. Enter — повторить бой";
            if (_duel.Step == Game.Step.Victory) return "Времена года спасены! Enter — сыграть снова";
            if (!_duel.IsDeciding) return "Enter — дальше";
            string swap = _duel.CanSwap ? "   1/2 — замена" : "";
            string wait = _duel.Step == Game.Step.River ? "отступить" : "ждать";
            if (_aiming) return "Нажмите Enter, когда метка в зелёной зоне!";
            return $"Enter — атака (сила {_duel.Power})   Пробел — {wait}{swap}";
        }
    }
}
