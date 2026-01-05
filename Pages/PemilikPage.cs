using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Forms; 
using CDesaDesktop.Models;

namespace CDesaDesktop.Pages
{
    public class PemilikPage : UserControl
    {
        public event Action<int>? OnLihatTanah;

        // Komponen UI
        TextBox txtCari = new();
        DataGridView grid = new();
        PemilikRepository repo = new();
        
        // Tombol-tombol aksi
        Button btnTambah = new() { Text = "+ Tambah Data", BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
        Button btnEdit = new() { Text = "✎ Edit" };
        Button btnHapus = new() { Text = "🗑 Hapus", ForeColor = Color.Red };
        Button btnLihatTanah = new() { Text = "Lihat Tanah", BackColor = Color.LightGreen };

        private int? _selectedPemilikId = null;

        public PemilikPage()
        {
            // Set double buffer agar rendering lebih halus & tidak kedip
            this.SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            this.UpdateStyles();

            BuildUI();
            LoadData();
        }

        void BuildUI()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;

            // ==========================================================
            // 1. CONTAINER HEADER (JUDUL + TOMBOL) - Dock Top
            // ==========================================================
            var headerContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 110, // Tinggi area header
                BackColor = Color.White,
                Padding = new Padding(10, 10, 10, 0)
            };

            // --- A. Judul Halaman ---
            var lblPage = new Label
            {
                Text = "Daftar Pemilik / Wajib Iuran",
                Dock = DockStyle.Top,
                Height = 45,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                ForeColor = Color.FromArgb(64, 64, 64)
            };

            // --- B. Toolbar (Tombol & Search) ---
            var pnlTool = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            // Posisi Tombol Manual (Absolute) agar rapi
            btnTambah.SetBounds(0, 10, 130, 35);
            btnTambah.FlatStyle = FlatStyle.Flat; btnTambah.FlatAppearance.BorderSize = 0;

            btnEdit.SetBounds(140, 10, 90, 35);
            btnHapus.SetBounds(240, 10, 90, 35);

            btnLihatTanah.SetBounds(340, 10, 120, 35);
            btnLihatTanah.FlatStyle = FlatStyle.Flat; btnLihatTanah.FlatAppearance.BorderSize = 0;

            // Search Box (Kanan)
            Label lblCari = new() { Text = "Cari:", AutoSize = true, Top = 18 };
            txtCari.Size = new Size(250, 28);
            txtCari.PlaceholderText = "Nama / No Wajib...";
            
            // Event Resize untuk menjaga search box tetap di kanan
            pnlTool.Resize += (s, e) =>
            {
                txtCari.Left = pnlTool.Width - txtCari.Width;
                txtCari.Top = 14;
                lblCari.Left = txtCari.Left - lblCari.Width - 10;
            };

            // Event Handlers
            btnTambah.Click += (s, e) => OpenInputForm(null);
            btnEdit.Click += (s, e) => EditSelected();
            btnHapus.Click += (s, e) => HapusSelected();
            btnLihatTanah.Click += (s, e) =>
            {
                if (_selectedPemilikId != null) OnLihatTanah?.Invoke(_selectedPemilikId.Value);
                else MessageBox.Show("Pilih pemilik dulu.");
            };
            txtCari.TextChanged += (s, e) => LoadData(txtCari.Text);

            pnlTool.Controls.AddRange(new Control[] { btnTambah, btnEdit, btnHapus, btnLihatTanah, lblCari, txtCari });

            // Masukkan Judul & Toolbar ke Header Container
            headerContainer.Controls.Add(pnlTool); // Fill sisa ruang
            headerContainer.Controls.Add(lblPage); // Top

            // ==========================================================
            // 2. GRID DATA - Dock Fill
            // ==========================================================
            var pnlGrid = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = Color.White
            };

            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.WhiteSmoke;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            
            // Setting Behavior
            grid.ReadOnly = true;
            grid.AutoGenerateColumns = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;

            // --- STYLING HEADER AGAR MUNCUL & CANTIK ---
            grid.EnableHeadersVisualStyles = false; // Wajib false agar warna custom jalan
            grid.ColumnHeadersVisible = true;       // Wajib true agar tidak kepotong
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = 45; // Tinggi header

            // Warna Header
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 235, 235);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(10, 0, 0, 0);

            // Warna Baris Data
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 10);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 120, 212); // Biru Windows
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
            grid.DefaultCellStyle.Padding = new Padding(10, 5, 0, 5);
            grid.RowTemplate.Height = 35; // Tinggi baris data

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0) _selectedPemilikId = (int)grid.Rows[e.RowIndex].Cells["PemilikId"].Value;
            };
            grid.CellDoubleClick += (s, e) => EditSelected();

            pnlGrid.Controls.Add(grid);

            // ==========================================================
            // 3. SUSUN KE HALAMAN (PENTING: URUTAN DOCKING)
            // ==========================================================
            // Tips: Tambahkan ke Controls, lalu atur Z-Order.
            
            Controls.Add(pnlGrid);          // Tambah Grid dulu
            Controls.Add(headerContainer);  // Tambah Header setelahnya

            // TRICK AGAR TIDAK KEPOTONG:
            // SendToBack() = Prioritas Docking Paling Tinggi (Menguasai Tepi)
            // BringToFront() = Prioritas Docking Paling Rendah (Mengisi Sisa / Tengah)
            
            headerContainer.SendToBack(); // Header ambil posisi Top duluan
            pnlGrid.BringToFront();       // Grid mengisi sisa ruang di bawah Header
        }

        void LoadData(string? keyword = null)
        {
            grid.DataSource = repo.GetAll(string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim());

            // Set Judul Kolom (Header Text)
            SetHeader("PemilikId", "ID", 20);
            SetHeader("Nama", "Nama Lengkap", 250);
            SetHeader("NomorWajibIuran", "No. ", 150);
            SetHeader("TempatTinggal", "Tempat Tinggal", 200);

            // Sembunyikan kolom teknis
            Hide("AlamatDetail"); Hide("DusunId"); Hide("Rt"); Hide("Rw"); Hide("Nik"); Hide("NoHp"); Hide("CreatedAt"); Hide("UpdatedAt");

            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.ClearSelection();     // Hapus highlight biru
            grid.CurrentCell = null;   // Hapus kotak fokus
            _selectedPemilikId = null; // Pastikan variabel ID juga kosong
        }

        // Helper untuk set header biar kodenya rapi
        void SetHeader(string colName, string title, int width)
        {
            if (grid.Columns[colName] != null)
            {
                grid.Columns[colName].HeaderText = title;
                // grid.Columns[colName].Width = width; // Opsional kalau mau fix width
            }
        }

        void Hide(string col) { if (grid.Columns[col] != null) grid.Columns[col].Visible = false; }

        void OpenInputForm(Pemilik? data)
        {
            using var f = new PemilikInputForm(data);
            if (f.ShowDialog() == DialogResult.OK)
            {
                LoadData(txtCari.Text);
            }
        }

        void EditSelected()
        {
            if (_selectedPemilikId == null) { MessageBox.Show("Pilih data dulu."); return; }
            if (grid.SelectedRows.Count == 0) return;

            var row = grid.SelectedRows[0];
            var p = new Pemilik
            {
                PemilikId = (int)row.Cells["PemilikId"].Value,
                Nama = row.Cells["Nama"].Value?.ToString() ?? "",
                NomorWajibIuran = row.Cells["NomorWajibIuran"].Value?.ToString(),
                TempatTinggal = row.Cells["TempatTinggal"].Value?.ToString()
            };
            OpenInputForm(p);
        }

        void HapusSelected()
        {
            if (_selectedPemilikId == null) { MessageBox.Show("Pilih data dulu."); return; }

            if (MessageBox.Show("Yakin hapus data ini?", "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            {
                try 
                {
                    repo.Delete(_selectedPemilikId.Value);
                    _selectedPemilikId = null;
                    LoadData(txtCari.Text);
                }
                catch (Exception ex) 
                { 
                    MessageBox.Show("Gagal hapus.\n" + ex.Message); 
                }
            }
        }
    }
}