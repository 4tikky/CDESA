using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;
using CDesaDesktop.Forms;

namespace CDesaDesktop.Pages
{
    public class BukuCPage : UserControl
    {
        private readonly PemilikRepository pemilikRepo = new();
        private readonly KepemilikanRepository kepRepo = new();

        private int? _selectedPemilikId = null;
        private int? _selectedTanahId = null;

        ComboBox cbPemilik = new();
        TextBox txtNo = new();
        TextBox txtTempat = new();
        Button btnMutasi = new(); 

        // Split container dijadikan field class agar bisa diakses logic hide/show
        SplitContainer split = new();
        
        DataGridView gridSawah = new();
        DataGridView gridKering = new();

        public BukuCPage()
        {
            // Optimasi rendering
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();

            Dock = DockStyle.Fill;
            BuildUI();
            LoadPemilik();
        }
        
        // Fungsi helper untuk dipanggil dari luar (Link Data Pemilik -> Buku C)
        public void BukaPemilik(int pemilikId)
        {
            cbPemilik.SelectedValue = pemilikId;
        }

        void BuildUI()
        {
            // Container Utama
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = Color.White
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58)); // Bar filter
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 45)); // Judul
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); // Grid Area
            Controls.Add(root);

            // 1. Bar Filter
            var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 8 };
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 40));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

            var lblPemilik = new Label { Text = "Nama Wajib - Iuran", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            cbPemilik.Dock = DockStyle.Fill;
            cbPemilik.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPemilik.SelectedIndexChanged += (s, e) => OnPemilikChanged();

            var lblNo = new Label { Text = "No", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            txtNo.Dock = DockStyle.Fill; txtNo.ReadOnly = true;

            var lblTempat = new Label { Text = "Tempat", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            txtTempat.Dock = DockStyle.Fill; txtTempat.ReadOnly = true;

            btnMutasi.Text = "Mutasi (Pindah Tangan)";
            btnMutasi.Dock = DockStyle.Fill;
            btnMutasi.Enabled = false;
            btnMutasi.BackColor = Color.FromArgb(255, 240, 240); // Merah muda pudar biar distinct
            btnMutasi.Click += (s, e) => DoMutasi(); 

            bar.Controls.Add(lblPemilik, 0, 0);
            bar.Controls.Add(cbPemilik, 1, 0);
            bar.Controls.Add(lblNo, 2, 0);
            bar.Controls.Add(txtNo, 3, 0);
            bar.Controls.Add(lblTempat, 4, 0);
            bar.Controls.Add(txtTempat, 5, 0);
            bar.Controls.Add(btnMutasi, 7, 0);

            root.Controls.Add(bar, 0, 0);

            // 2. Judul
            var title = new Label
            {
                Text = "Buku C - CDesa (Desa Deyangan)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 212),
                TextAlign = ContentAlignment.MiddleLeft
            };
            root.Controls.Add(title, 0, 1);

            // 3. Area Grid (Split Container)
            // PERBAIKAN: Ubah Orientation jadi HORIZONTAL (Atas-Bawah)
            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal; 
            split.SplitterWidth = 8;
            split.BackColor = Color.WhiteSmoke; // Warna pembatas

            var gbSawah = new GroupBox { Text = "DATA SAWAH", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            gbSawah.Padding = new Padding(5, 20, 5, 5); // Padding atas agak besar biar ga nabrak teks GroupBox
            SetupGridBukuC(gridSawah);
            gbSawah.Controls.Add(gridSawah);

            var gbKering = new GroupBox { Text = "DATA TANAH KERING", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            gbKering.Padding = new Padding(5, 20, 5, 5);
            SetupGridBukuC(gridKering);
            gbKering.Controls.Add(gridKering);

            split.Panel1.Controls.Add(gbSawah);
            split.Panel2.Controls.Add(gbKering);

            root.Controls.Add(split, 0, 2);
        }

        void SetupGridBukuC(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AutoGenerateColumns = false; 

            // Style Header
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 230, 230);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            grid.ColumnHeadersHeight = 35;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9);

            grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Persil", DataPropertyName = "NoPersil", FillWeight=15 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Huruf", DataPropertyName = "Huruf", FillWeight=10 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kelas", DataPropertyName = "Kelas", FillWeight=10 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "L (Ha)", DataPropertyName = "LuasHa", FillWeight=10 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "da", DataPropertyName = "LuasDa", FillWeight=8 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "R", DataPropertyName = "LuasR", FillWeight=8 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "S", DataPropertyName = "LuasS", FillWeight=8 });
            // Iuran digabung atau ambil salah satu sample (misal R) biar ga penuh
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Iuran (Rp)", DataPropertyName = "IuranR", FillWeight=15 }); 
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sebab & Tgl Perubahan", DataPropertyName = "Perubahan", FillWeight=40 });
            
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TanahId", DataPropertyName = "TanahId", Visible = false });

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (grid.Rows[e.RowIndex].DataBoundItem is BukuCRow item)
                {
                    _selectedTanahId = item.TanahId;
                    btnMutasi.Enabled = (_selectedPemilikId != null && _selectedTanahId != null);
                }
            };
        }

        void LoadPemilik()
        {
            var list = pemilikRepo.GetAll(null);
            cbPemilik.DataSource = list;
            cbPemilik.DisplayMember = "Nama";
            cbPemilik.ValueMember = "PemilikId";
            cbPemilik.SelectedIndex = -1;
        }

        void OnPemilikChanged()
        {
            if (cbPemilik.SelectedItem is not Pemilik p) return;

            _selectedPemilikId = p.PemilikId;
            _selectedTanahId = null;
            btnMutasi.Enabled = false;

            txtNo.Text = p.NomorWajibIuran ?? "";
            txtTempat.Text = p.TempatTinggal ?? "";

            // Ambil Data
            var listSawah = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "SAWAH");
            var listKering = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "TANAH_KERING");

            gridSawah.DataSource = listSawah;
            gridKering.DataSource = listKering;

            // === LOGIC HIDE/SHOW (ATAS BAWAH) ===
            bool adaSawah = listSawah.Count > 0;
            bool adaKering = listKering.Count > 0;

            // Reset dulu (buka semua)
            split.Panel1Collapsed = false;
            split.Panel2Collapsed = false;

            if (adaSawah && adaKering)
            {
                // Kalau ada dua-duanya, bagi rata 50:50
                // Trick: set splitter distance setelah layout update
                this.BeginInvoke(new Action(() => { split.SplitterDistance = split.Height / 2; }));
            }
            else if (adaSawah && !adaKering)
            {
                // Hanya Sawah -> Sembunyikan Bawah
                split.Panel2Collapsed = true;
            }
            else if (!adaSawah && adaKering)
            {
                // Hanya Kering -> Sembunyikan Atas
                split.Panel1Collapsed = true;
            }
            else 
            {
                // Kosong semua? Biarkan tampil dua-duanya (kosong) supaya user tau strukturnya
                // Atau sembunyikan salah satu kalau mau clean
            }

            // Hapus seleksi otomatis di kedua tabel
            gridSawah.ClearSelection();
            gridSawah.CurrentCell = null;
            
            gridKering.ClearSelection();
            gridKering.CurrentCell = null;
        }

        void DoMutasi()
        {
            if (_selectedPemilikId == null || _selectedTanahId == null)
            {
                MessageBox.Show("Pilih pemilik dan klik salah satu baris tanah.");
                return;
            }

            using var f = new MutasiForm(_selectedPemilikId.Value);
            if (f.ShowDialog() != DialogResult.OK) return;

            try
            {
                // PERBAIKAN: Tambah parameter fileBukti
                kepRepo.Mutasi(
                    tanahId: _selectedTanahId.Value,
                    pemilikBaruId: f.PemilikBaruId,
                    tanggal: f.Tanggal,
                    sebab: f.Sebab,
                    fileBukti: f.FileBukti ?? "" // <--- Kirim file disini
                );

                MessageBox.Show("Mutasi berhasil!");
                OnPemilikChanged(); 
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal Mutasi: " + ex.Message);
            }
        }
    }
}