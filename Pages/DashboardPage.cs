using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;

namespace CDesaDesktop.Pages
{
    public class DashboardPage : UserControl
    {
        private readonly DashboardRepository repo = new();

        public event Action? OnOpenPemilik;
        public event Action? OnOpenTanah;
        public event Action? OnOpenBukuC;

        private readonly Label lblTitle = new()
        {
            Text = "Dashboard",
            Dock = DockStyle.Top,
            Height = 60,
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(12, 0, 0, 0),
            BackColor = Color.White
        };

        private FlowLayoutPanel pnlCards = new();

        private Label valPemilik = new();
        private Label valTanah = new();
        private Label valSawah = new();
        private Label valKering = new();
        private Label valMutasi = new();

        private readonly DataGridView gridLog = new();

        public DashboardPage()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;
            BuildUI();
            LoadData();
        }

        void BuildUI()
        {
            // ===== PANEL RECENT (FILL) =====
            var pnlRecent = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12),
                BackColor = Color.White
            };

            var lblRecent = new Label
            {
                Text = "Aktivitas Terbaru (Mutasi)",
                Dock = DockStyle.Top,
                Height = 32,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Padding = new Padding(0, 0, 0, 6)
            };

            SetupGrid(gridLog);

            pnlRecent.Controls.Add(gridLog);
            pnlRecent.Controls.Add(lblRecent);

            // ===== CARDS (TOP) =====
            pnlCards = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,

                // ✅ jangan fixed height pendek; biar ikut isi
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,

                Padding = new Padding(12, 8, 12, 8),
                BackColor = Color.White,
                WrapContents = false,
                AutoScroll = true
            };

            var (cardPemilik, v1) = MakeCard("Total Pemilik", "Klik untuk buka Data Pemilik");
            valPemilik = v1;

            var (cardTanah, v2) = MakeCard("Total Tanah", "Klik untuk buka Data Tanah");
            valTanah = v2;

            var (cardSawah, v3) = MakeCard("Tanah Sawah", "Klik untuk buka Buku C");
            valSawah = v3;

            var (cardKering, v4) = MakeCard("Tanah Kering", "Klik untuk buka Buku C");
            valKering = v4;

            var (cardMutasi, v5) = MakeCard("Total Mutasi", "Klik untuk buka Buku C");
            valMutasi = v5;

            pnlCards.Controls.Add(cardPemilik);
            pnlCards.Controls.Add(cardTanah);
            pnlCards.Controls.Add(cardSawah);
            pnlCards.Controls.Add(cardKering);
            pnlCards.Controls.Add(cardMutasi);

            // ✅ klik harus rekursif (label/tablelayout juga ikut)
            WireClickRecursive(cardPemilik, () => OnOpenPemilik?.Invoke());
            WireClickRecursive(cardTanah, () => OnOpenTanah?.Invoke());
            WireClickRecursive(cardSawah, () => OnOpenBukuC?.Invoke());
            WireClickRecursive(cardKering, () => OnOpenBukuC?.Invoke());
            WireClickRecursive(cardMutasi, () => OnOpenBukuC?.Invoke());

            // ===== PENTING: URUTAN ADD (Dock) =====
            Controls.Clear();
            Controls.Add(pnlRecent);  // Fill
            Controls.Add(pnlCards);   // Top
            Controls.Add(lblTitle);   // Top
        }

        void SetupGrid(DataGridView g)
        {
            g.Dock = DockStyle.Fill;
            g.ReadOnly = true;
            g.AllowUserToAddRows = false;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.FixedSingle;

            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersHeight = 36;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 235, 235);
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            g.RowTemplate.Height = 30;
        }

        (Panel panel, Label valueLabel) MakeCard(string title, string hint)
        {
            var p = new Panel
            {
                Width = 260,
                Height = 150,
                BackColor = Color.FromArgb(245, 247, 250),
                Margin = new Padding(0, 0, 12, 0),
                Padding = new Padding(12),
                Cursor = Cursors.Hand
            };

            var tbl = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3
            };

            // title, value, hint
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tbl.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblT = new Label
            {
                Text = title,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 80, 80),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = true
            };

            var lblV = new Label
            {
                Text = "0",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 212),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 5, 0, 5),
                AutoSize = true
            };

            var lblH = new Label
            {
                Text = hint,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 9f),
                ForeColor = Color.FromArgb(120, 120, 120),
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = false,
            };

            tbl.Controls.Add(lblT, 0, 0);
            tbl.Controls.Add(lblV, 0, 1);
            tbl.Controls.Add(lblH, 0, 2);

            p.Controls.Add(tbl);

            // hover
            p.MouseEnter += (s, e) => p.BackColor = Color.FromArgb(235, 240, 246);
            p.MouseLeave += (s, e) => p.BackColor = Color.FromArgb(245, 247, 250);

            return (p, lblV);
        }

        // ✅ FIX: klik harus nyebar ke semua child controls
        void WireClickRecursive(Control root, Action action)
        {
            void Apply(Control c)
            {
                c.Cursor = Cursors.Hand;
                c.Click += (s, e) => action();

                foreach (Control ch in c.Controls)
                    Apply(ch);
            }

            Apply(root);
        }

        public void LoadData()
        {
            try
            {
                var stats = repo.GetStats();
                valPemilik.Text = stats.TotalPemilik.ToString();
                valTanah.Text = stats.TotalTanah.ToString();
                valSawah.Text = stats.TotalSawah.ToString();
                valKering.Text = stats.TotalKering.ToString();
                valMutasi.Text = stats.TotalMutasi.ToString();

                gridLog.DataSource = repo.GetRecentMutasi(15);

                if (gridLog.Columns["Tanggal"] != null) gridLog.Columns["Tanggal"].HeaderText = "Tanggal";
                if (gridLog.Columns["NoPersil"] != null) gridLog.Columns["NoPersil"].HeaderText = "No Persil & huruf bagian Persil";
                if (gridLog.Columns["Dari"] != null) gridLog.Columns["Dari"].HeaderText = "Dari Pemilik";
                if (gridLog.Columns["Ke"] != null) gridLog.Columns["Ke"].HeaderText = "Ke Pemilik";
                if (gridLog.Columns["Sebab"] != null) gridLog.Columns["Sebab"].HeaderText = "Sebab";

                gridLog.ClearSelection();
                gridLog.CurrentCell = null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal load dashboard: " + ex.Message);
            }
        }
    }
}
