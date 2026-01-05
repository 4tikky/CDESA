using System;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Forms;

namespace CDesaDesktop
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Database.Initialize();

            Application.Run(new CDesaDesktop.Forms.MainWindow());

        }
    }
}
