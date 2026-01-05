using System;
using System.Windows.Forms;

namespace CDesaDesktop.Forms
{
    public class MainMenuForm : Form
    {
        Button btnPemilik = new();
        Button btnTanah = new();
        Button btnMutasi = new();

        public MainMenuForm()
        {
            Text = "CDesa - Sistem Data Tanah Desa Deyangan";
            Width = 500;
            Height = 300;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;

            Label title = new()
            {
                Text = "MENU UTAMA",
                AutoSize = false,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 60,
                Font = new System.Drawing.Font("Segoe UI", 14, System.Drawing.FontStyle.Bold)
            };

            btnPemilik.Text = "Data Pemilik";
            btnTanah.Text = "Data Tanah";
            btnMutasi.Text = "Kepemilikan / Mutasi";

            btnPemilik.SetBounds(150, 80, 200, 35);
            btnTanah.SetBounds(150, 120, 200, 35);
            btnMutasi.SetBounds(150, 160, 200, 35);

            //btnPemilik.Click += (s, e) => new PemilikForm().ShowDialog();
            //btnTanah.Click += (s, e) => new TanahForm().ShowDialog();
            //btnMutasi.Click += (s, e) => new BukuCPage().ShowDialog();

            Controls.AddRange(new Control[]
            {
                title,
                btnPemilik,
                btnTanah,
                btnMutasi
            });
        }
    }
}
