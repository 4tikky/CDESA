using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Forms; // Untuk TanahInputForm & TanahDetailForm
using CDesaDesktop.Models;

namespace CDesaDesktop.Pages
{
    public class TanahPage : UserControl
    {
        private readonly TanahRepository repo = new();
        private int? _selectedTanahId = null;

        // Komponen UI
        DataGridView grid = new();
        TextBox txtCari = new();
        ComboBox cbFilterJenis = new();
        ComboBox cbFilterAktif = new();
        TextBox txtFilterKelas = new();

        Button btnTambah = new() { Text = "+ Tambah Data", BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
        Button btnEdit = new() { Text = "✎ Edit" };
        Button btnHapus = new() { Text = "🗑 Hapus", ForeColor = Color.Red };
        Button btnRincian = new() { Text = "📄 Riwayat & Rincian", BackColor = Color.LightYellow };

        public TanahPage()
        {
            // Set double buffer untuk performa rendering
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();

            BuildUI();
            LoadData();
        }

        void BuildUI()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;

            // ==========================================
            // 1. HEADER (Judul + Tombol Aksi)
            // ==========================================
            var headerContainer = new Panel { Dock = DockStyle.Top, Height = 100, BackColor = Color.White, Padding = new Padding(10) };
            
            var lblTitle = new Label { 
                Text = "Daftar Tanah Desa (Persil)", 
                Dock = DockStyle.Top, Height = 40, 
                Font = new Font("Segoe UI", 16, FontStyle.Bold), 
                TextAlign = ContentAlignment.MiddleLeft 
            };

            var pnlToolbar = new Panel { Dock = DockStyle.Fill };
            
            btnTambah.SetBounds(0, 10, 130, 35);
            btnTambah.FlatStyle = FlatStyle.Flat; btnTambah.FlatAppearance.BorderSize = 0;
            
            btnEdit.SetBounds(140, 10, 80, 35);
            btnHapus.SetBounds(230, 10, 80, 35);
            
            btnRincian.SetBounds(320, 10, 150, 35);
            btnRincian.FlatStyle = FlatStyle.Flat; btnRincian.FlatAppearance.BorderSize = 0;

            pnlToolbar.Controls.AddRange(new Control[] { btnTambah, btnEdit, btnHapus, btnRincian });

            headerContainer.Controls.Add(pnlToolbar);
            headerContainer.Controls.Add(lblTitle);
            
            // ==========================================
            // 2. FILTER BAR (Search + Filter Jenis/Kelas)
            // ==========================================
            var pnlFilter = new Panel { Dock = DockStyle.Top, Height = 50, BackColor = Color.WhiteSmoke, Padding = new Padding(10) };
            
            Label L(string t, int x) => new() { Text = t, Left = x, Top = 15, AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };

            // Cari
            pnlFilter.Controls.Add(L("Cari:", 10));
            txtCari.SetBounds(50, 12, 200, 25);
            txtCari.PlaceholderText = "No Persil / Lokasi...";
            
            // Filter Jenis
            pnlFilter.Controls.Add(L("Jenis:", 270));
            cbFilterJenis.Items.AddRange(new object[] { "", "SAWAH", "TANAH_KERING" });
            cbFilterJenis.SetBounds(315, 12, 130, 25);
            cbFilterJenis.DropDownStyle = ComboBoxStyle.DropDownList;

            // Filter Kelas
            pnlFilter.Controls.Add(L("Kelas:", 460));
            txtFilterKelas.SetBounds(510, 12, 100, 25);

            // Filter Status
            pnlFilter.Controls.Add(L("Status:", 630));
            cbFilterAktif.Items.AddRange(new object[] { "", "Aktif", "Nonaktif" });
            cbFilterAktif.SelectedIndex = 1; // Default Aktif
            cbFilterAktif.SetBounds(680, 12, 100, 25);
            cbFilterAktif.DropDownStyle = ComboBoxStyle.DropDownList;

            Button btnApply = new() { Text = "Terapkan", Left = 800, Top = 10, Width = 80, Height = 28 };
            
            pnlFilter.Controls.AddRange(new Control[] { txtCari, cbFilterJenis, txtFilterKelas, cbFilterAktif, btnApply });

            // Events Filter
            btnApply.Click += (s, e) => LoadData();
            txtCari.KeyDown += (s, e) => { if(e.KeyCode == Keys.Enter) LoadData(); };

            // ==========================================
            // 3. GRID
            // ==========================================
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10), BackColor = Color.White };
            
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            
            grid.ReadOnly = true;
            grid.AutoGenerateColumns = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;

            // Style Header
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersVisible = true;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 42;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 235, 235);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;

            grid.CellClick += (s, e) => 
            {
                if (e.RowIndex >= 0) _selectedTanahId = Convert.ToInt32(grid.Rows[e.RowIndex].Cells["TanahId"].Value);
            };
            grid.CellDoubleClick += (s, e) => EditSelected();

            pnlGrid.Controls.Add(grid);

            // ==========================================
            // SUSUN LAYOUT (Z-Order Trick)
            // ==========================================
            Controls.Add(pnlGrid);        // Grid paling bawah (Fill)
            Controls.Add(pnlFilter);      // Filter di tengah (Top)
            Controls.Add(headerContainer);// Header paling atas (Top)

            headerContainer.SendToBack(); // Dock Top priority 1
            pnlFilter.SendToBack();       // Dock Top priority 2
            pnlGrid.BringToFront();       // Fill sisa ruang

            // Event Handlers Tombol
            btnTambah.Click += (s, e) => OpenInputForm(null);
            btnEdit.Click += (s, e) => EditSelected();
            btnHapus.Click += (s, e) => HapusSelected();
            btnRincian.Click += (s, e) => OpenDetail();
        }

        void LoadData()
        {
            string? kw = string.IsNullOrWhiteSpace(txtCari.Text) ? null : txtCari.Text.Trim();
            string? jenis = string.IsNullOrWhiteSpace(cbFilterJenis.Text) ? null : cbFilterJenis.Text.Trim();
            string? kelas = string.IsNullOrWhiteSpace(txtFilterKelas.Text) ? null : txtFilterKelas.Text.Trim();

            int? aktif = null;
            if (cbFilterAktif.Text == "Aktif") aktif = 1;
            else if (cbFilterAktif.Text == "Nonaktif") aktif = 0;

            grid.DataSource = repo.GetAll(kw, jenis, kelas, aktif);

            // Set Header Grid
            SetHeader("TanahId", "ID", 50);
            SetHeader("JenisTanah", "Jenis", 100);
            SetHeader("NoPersil", "No Persil", 100);
            SetHeader("HurufBagianPersil", "Huruf", 80);
            SetHeader("KelasTanah", "Kelas", 80);
            SetHeader("LokasiKeterangan", "Lokasi", 200);
            
            // Format Kolom Angka (Luas & Iuran digabung biar irit tempat, atau sembunyikan sebagian)
            SetHeader("LuasHa", "L (Ha)", 60);
            SetHeader("LuasDa", "da", 50);
            SetHeader("LuasR", "R", 50);
            SetHeader("LuasS", "S", 50);

            // Hide kolom iuran biar tabel ga kepanjangan (bisa dilihat di detail/edit)
            Hide("IuranHa"); Hide("IuranDa"); Hide("IuranR"); Hide("IuranS"); 
            Hide("CreatedAt"); Hide("UpdatedAt"); Hide("Aktif");

            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.ClearSelection();
            grid.CurrentCell = null;
            _selectedTanahId = null; // Reset ID terpilih
        }

        void SetHeader(string col, string text, int width)
        {
            if (grid.Columns[col] != null)
            {
                grid.Columns[col].HeaderText = text;
                // grid.Columns[col].FillWeight = width; // Opsional
            }
        }

        void Hide(string col) { if (grid.Columns[col] != null) grid.Columns[col].Visible = false; }

        void OpenInputForm(Tanah? t)
        {
            using var f = new TanahInputForm(t);
            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadData();
            }
        }

        void EditSelected()
        {
            if (_selectedTanahId == null) { MessageBox.Show("Pilih data tanah dulu."); return; }
            if (grid.SelectedRows.Count == 0) return;

            // Ambil object row lengkap dari grid untuk dikirim ke form
            var row = grid.SelectedRows[0].DataBoundItem as Tanah;
            if (row != null) OpenInputForm(row);
        }

        void HapusSelected()
        {
            if (_selectedTanahId == null) { MessageBox.Show("Pilih data dulu."); return; }

            if (MessageBox.Show("Yakin hapus data tanah ini?", "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try
                {
                    repo.Delete(_selectedTanahId.Value);
                    LoadData();
                    _selectedTanahId = null;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal menghapus (Data mungkin terkait mutasi/kepemilikan).\n" + ex.Message);
                }
            }
        }

        void OpenDetail()
        {
            if (_selectedTanahId == null || grid.SelectedRows.Count == 0)
            {
                MessageBox.Show("Pilih tanah di tabel dulu.");
                return;
            }
            
            var row = grid.SelectedRows[0].DataBoundItem as Tanah;
            if (row != null)
            {
                using var f = new TanahDetailForm(row); // Menggunakan form detail yang sudah dibuat sebelumnya
                f.ShowDialog();
            }
        }
    }
}