using System;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Forms;
using QuestPDF.Infrastructure;

namespace CDesaDesktop
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {   
            QuestPDF.Settings.License = LicenseType.Community;
            // Konfigurasi standar Windows Forms
            ApplicationConfiguration.Initialize();

            try 
            {
                Database.Initialize();

                Application.Run(new MainWindow());
            }
            catch (Exception ex)
            {
                // Kalau ada error fatal (misal database korup), munculkan pesan ini
                MessageBox.Show($"Gagal menjalankan aplikasi:\n{ex.Message}", "Fatal Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}