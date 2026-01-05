using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Pages;

namespace CDesaDesktop.Forms
{
    public class MainWindow : Form
    {
        private Panel sidebar = new();
        private Panel header = new();
        private Panel content = new();

        private readonly List<Button> menuButtons = new();

        // Button dijadikan field class agar bisa diakses oleh Navigate
        Button btnBukuC;
        Button btnPemilik;
        Button btnTanah;

        public MainWindow()
        {
            Text = "CDesa - Sistem Data Tanah Desa Deyangan";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 650);
            Font = new Font("Segoe UI", 10);

            BuildLayout();

            // Default page: Buku C
            var page = new BukuCPage();
            Navigate(page, btnBukuC);
        }

        void BuildLayout()
        {
            // ===== HEADER =====
            header.Dock = DockStyle.Top;
            header.Height = 60;
            header.BackColor = Color.FromArgb(0, 120, 212);

            var lblTitle = new Label
            {
                Text = "CDesa | Sistem Data Tanah Desa Deyangan",
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(18, 0, 0, 0),
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };
            header.Controls.Add(lblTitle);

            // ===== SIDEBAR =====
            sidebar.Dock = DockStyle.Left;
            sidebar.Width = 240;
            sidebar.BackColor = Color.FromArgb(32, 42, 52);

            var userBox = new Panel { Dock = DockStyle.Top, Height = 130 };
            var lblUser = new Label
            {
                Text = "ADMINISTRATOR\nSekretaris Desa",
                ForeColor = Color.White,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11, FontStyle.Bold)
            };
            userBox.Controls.Add(lblUser);

            var menuPanel = new Panel { Dock = DockStyle.Fill };

            // Inisialisasi tombol
            btnBukuC = MakeMenuButton("📘  Buku C (Input Mutasi)");
            btnPemilik = MakeMenuButton("👤  Data Pemilik");
            btnTanah = MakeMenuButton("🌾  Data Tanah");

            // === LOGIK NAVIGASI ===
            
            // 1. Tombol Buku C
            btnBukuC.Click += (s, e) => Navigate(new BukuCPage(), btnBukuC);

            // 2. Tombol Pemilik (Disini logic link-nya)
            btnPemilik.Click += (s, e) =>
            {
                var pPage = new PemilikPage();
                
                // Ketika event OnLihatTanah dipanggil dari PemilikPage...
                pPage.OnLihatTanah += (idPemilik) => 
                {
                    // ...kita buat BukuCPage baru
                    var bPage = new BukuCPage();
                    
                    // ...kita suruh dia buka pemilik tersebut
                    bPage.BukaPemilik(idPemilik);
                    
                    // ...lalu kita navigasi ke sana
                    Navigate(bPage, btnBukuC);
                };

                Navigate(pPage, btnPemilik);
            };

            // 3. Tombol Tanah
            btnTanah.Click += (s, e) => Navigate(new TanahPage(), btnTanah);

            menuButtons.Clear();
            menuButtons.Add(btnBukuC);
            menuButtons.Add(btnPemilik);
            menuButtons.Add(btnTanah);

            menuPanel.Controls.Add(btnTanah);
            menuPanel.Controls.Add(btnPemilik);
            menuPanel.Controls.Add(btnBukuC);

            sidebar.Controls.Clear();
            sidebar.Controls.Add(menuPanel);
            sidebar.Controls.Add(userBox);

            // ===== CONTENT =====
            content.Dock = DockStyle.Fill;
            content.BackColor = Color.White;

            Controls.Add(content);
            Controls.Add(sidebar);
            Controls.Add(header);
        }

        public void Navigate(UserControl page, Button activeButton)
        {
            content.Controls.Clear();
            page.Dock = DockStyle.Fill;
            content.Controls.Add(page);

            foreach (var b in menuButtons)
            {
                b.Tag = null;
                b.BackColor = Color.FromArgb(32, 42, 52); // Reset warna
            }

            if (activeButton != null)
            {
                activeButton.Tag = "active";
                activeButton.BackColor = Color.FromArgb(0, 120, 212); // Highlight Biru
            }
        }

        Button MakeMenuButton(string text)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Top,
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(32, 42, 52),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(18, 0, 0, 0)
            };
            btn.FlatAppearance.BorderSize = 0;

            btn.MouseEnter += (s, e) =>
            {
                if (!btn.Tag?.Equals("active") ?? true)
                    btn.BackColor = Color.FromArgb(45, 58, 70);
            };
            btn.MouseLeave += (s, e) =>
            {
                if (!btn.Tag?.Equals("active") ?? true)
                    btn.BackColor = Color.FromArgb(32, 42, 52);
            };

            return btn;
        }
    }
}