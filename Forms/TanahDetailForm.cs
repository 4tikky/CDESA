using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class TanahDetailForm : Form
    {
        private readonly KepemilikanRepository kepRepo = new();
        private readonly Tanah _tanah;

        public TanahDetailForm(Tanah t)
        {
            _tanah = t;
            Text = $"Rincian Persil: {t.NoPersil}";
            Size = new Size(800, 600);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            BuildUI();
            LoadRiwayat();
        }

        void BuildUI()
        {
            // 1. JUDUL ATAS
            var lblTitle = new Label
            {
                Text = "Rincian Persil",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 212), // Biru OpenSID
                Dock = DockStyle.Top,
                Height = 50,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(20, 0, 0, 0)
            };
            Controls.Add(lblTitle);

            // 2. PANEL INFO (Atas)
            var pnlInfo = new Panel { Dock = DockStyle.Top, Height = 180, Padding = new Padding(20) };
            
            // Helper bikin label
            void AddRow(string label, string value, int top)
            {
                var lblKey = new Label { Text = label, Left = 20, Top = top, Width = 150, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
                var lblVal = new Label { Text = ":  " + value, Left = 170, Top = top, Width = 500, Font = new Font("Segoe UI", 10) };
                pnlInfo.Controls.Add(lblKey);
                pnlInfo.Controls.Add(lblVal);
            }

            AddRow("No. Persil", _tanah.NoPersil, 10);
            AddRow("Huruf / Bagian", _tanah.HurufBagianPersil ?? "-", 40);
            AddRow("Kelas Tanah", _tanah.KelasTanah ?? "-", 70);
            AddRow("Luas Total", $"{_tanah.LuasHa} Ha, {_tanah.LuasDa} da, {_tanah.LuasR} r, {_tanah.LuasS} m²", 100);
            AddRow("Lokasi", _tanah.LokasiKeterangan ?? "-", 130);

            // Garis pembatas
            var line = new Label { Text = "", Height = 2, BackColor = Color.LightGray, Dock = DockStyle.Bottom };
            pnlInfo.Controls.Add(line);
            
            Controls.Add(pnlInfo);

            // 3. TABEL RIWAYAT (Bawah)
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
            
            var lblGridTitle = new Label 
            { 
                Text = "Daftar Riwayat Mutasi / Kepemilikan", 
                Dock = DockStyle.Top, 
                Height = 40,
                Font = new Font("Segoe UI", 12, FontStyle.Bold) 
            };
            
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ReadOnly = true,
                RowHeadersVisible = false,
                AllowUserToAddRows = false,
                BackgroundColor = Color.WhiteSmoke,
                BorderStyle = BorderStyle.None
            };
            // Style Header biar mirip web
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            grid.ColumnHeadersHeight = 35;

            pnlGrid.Controls.Add(grid);
            pnlGrid.Controls.Add(lblGridTitle);
            Controls.Add(pnlGrid);

            // Simpan referensi grid ke property form supaya bisa diakses LoadRiwayat
            this.Tag = grid; 
        }

        void LoadRiwayat()
        {
            if (Tag is DataGridView grid)
            {
                grid.DataSource = kepRepo.GetRiwayatByTanah(_tanah.TanahId);
                
                // Rapikan kolom
                if (grid.Columns["NamaPemilik"] != null) grid.Columns["NamaPemilik"].HeaderText = "Nama Pemilik";
                if (grid.Columns["Status"] != null) grid.Columns["Status"].HeaderText = "Status";
            }
        }
    }
}