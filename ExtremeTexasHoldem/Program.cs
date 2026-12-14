using System;
using System.Windows.Forms;
using ExtremeTexasHoldem.UI;

namespace ExtremeTexasHoldem
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new DuelForm());
        }
    }
}
