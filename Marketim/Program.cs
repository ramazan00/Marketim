using System;
using System.Windows.Forms;
using Marketim.Forms;

namespace Marketim
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Db.EnsureInitialized();
            Application.Run(new FormLogin());
        }
    }
}
