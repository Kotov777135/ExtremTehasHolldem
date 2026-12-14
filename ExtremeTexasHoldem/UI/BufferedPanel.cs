using System.Windows.Forms;
using System.Drawing;

namespace ExtremeTexasHoldem.UI
{
    /// <summary>
    /// Панель с двойной буферизацией — рисуется в памяти и выводится одним блитом,
    /// поэтому не мерцает и не «обновляется сверху вниз», как на старых телевизорах.
    /// </summary>
    public sealed class BufferedPanel : Panel
    {
        public BufferedPanel()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            ResizeRedraw = true;
        }
    }
}
