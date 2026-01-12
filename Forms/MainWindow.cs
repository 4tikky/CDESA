using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Pages;
using CDesaDesktop.Data;

namespace CDesaDesktop.Forms
{
    public class MainWindow : Form
    {
        private readonly Panel sidebar = new();
        private readonly Panel header = new();
        private readonly Panel content = new();

        private readonly List<Button> menuButtons = new();

        // menu buttons
        private readonly Button btnDashboard = new();
        private readonly Button btnBukuC = new();
        private readonly Button btnPemilik = new();
        private readonly Button btnTanah = new();

        // ✅ repo untuk resolve pemilik aktif dari tanah
        private readonly KepemilikanRepository kepRepo = new();

        public MainWindow()
        {
            Text = "CDesa - Sistem Data Tanah Desa Deyangan";
            WindowState = FormWindowState.Maximized;
            MinimumSize = new Size(1100, 650);
            Font = new Font("Segoe UI", 10);

            BuildLayout();

            // ✅ Default page: Dashboard
            var d = new DashboardPage();
            d.OnOpenPemilik += () => Navigate(new PemilikPage(), btnPemilik);
            d.OnOpenTanah += () => Navigate(CreateTanahPageWired(), btnTanah);
            d.OnOpenBukuC += () => Navigate(new BukuCPage(), btnBukuC);

            Navigate(d, btnDashboard);
        }

        // ✅ TanahPage (read-only) + bisa lompat ke BukuC
        TanahPage CreateTanahPageWired()
        {
            var tPage = new TanahPage();

            tPage.ResolvePemilikAktifId = (tanahId) => kepRepo.GetPemilikAktifIdByTanah(tanahId);

            tPage.NavigateToBukuC = (pemilikId, tanahId) =>
            {
                var bPage = new BukuCPage();
                Navigate(bPage, btnBukuC);
                bPage.BukaPemilikDanSorotTanah(pemilikId, tanahId);
            };

            return tPage;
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

            // Setup tombol menu
            SetupMenuButton(btnDashboard, "🏠  Dashboard");
            SetupMenuButton(btnBukuC, "📘  Buku C (Input Mutasi)");
            SetupMenuButton(btnPemilik, "👤  Data Pemilik");
            SetupMenuButton(btnTanah, "🌾  Data Tanah");

            // ===== NAVIGASI =====

            // 0. Dashboard
            btnDashboard.Click += (s, e) =>
            {
                var d = new DashboardPage();

                d.OnOpenPemilik += () => Navigate(new PemilikPage(), btnPemilik);
                d.OnOpenTanah += () => Navigate(CreateTanahPageWired(), btnTanah);
                d.OnOpenBukuC += () => Navigate(new BukuCPage(), btnBukuC);

                Navigate(d, btnDashboard);
            };

            // 1. Buku C
            btnBukuC.Click += (s, e) => Navigate(new BukuCPage(), btnBukuC);

            // 2. Pemilik (link ke BukuC via event)
            btnPemilik.Click += (s, e) =>
            {
                var pPage = new PemilikPage();

                pPage.OnLihatTanah += (idPemilik) =>
                {
                    var bPage = new BukuCPage();
                    Navigate(bPage, btnBukuC);
                    bPage.BukaPemilik(idPemilik);
                };

                Navigate(pPage, btnPemilik);
            };

            // 3. Tanah
            btnTanah.Click += (s, e) => Navigate(CreateTanahPageWired(), btnTanah);

            // daftar menu untuk styling active
            menuButtons.Clear();
            menuButtons.Add(btnDashboard);
            menuButtons.Add(btnBukuC);
            menuButtons.Add(btnPemilik);
            menuButtons.Add(btnTanah);

            // urutan tampilan
            menuPanel.Controls.Add(btnTanah);
            menuPanel.Controls.Add(btnPemilik);
            menuPanel.Controls.Add(btnBukuC);
            menuPanel.Controls.Add(btnDashboard);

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

        public void Navigate(UserControl page, Button? activeButton)
        {
            content.Controls.Clear();
            page.Dock = DockStyle.Fill;
            content.Controls.Add(page);

            foreach (var b in menuButtons)
            {
                b.Tag = null;
                b.BackColor = Color.FromArgb(32, 42, 52);
            }

            if (activeButton != null)
            {
                activeButton.Tag = "active";
                activeButton.BackColor = Color.FromArgb(0, 120, 212);
            }
        }

        void SetupMenuButton(Button btn, string text)
        {
            btn.Text = text;
            btn.Dock = DockStyle.Top;
            btn.Height = 50;
            btn.FlatStyle = FlatStyle.Flat;
            btn.ForeColor = Color.White;
            btn.BackColor = Color.FromArgb(32, 42, 52);
            btn.TextAlign = ContentAlignment.MiddleLeft;
            btn.Padding = new Padding(18, 0, 0, 0);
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
        }
    }
}
