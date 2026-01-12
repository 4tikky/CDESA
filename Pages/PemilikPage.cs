using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;
using CDesaDesktop.Forms;

namespace CDesaDesktop.Pages
{
    public class PemilikPage : UserControl
    {
        public event Action<int>? OnLihatTanah;

        // --- 3 KOLOM PENCARIAN ---
        private TextBox txtCariNama = new() { PlaceholderText = "Filter Nama...", Width = 150, Height = 30, Margin = new Padding(4, 0, 4, 0) };
        private TextBox txtCariNomor = new() { PlaceholderText = "Filter No. Wajib...", Width = 120, Height = 30, Margin = new Padding(4, 0, 4, 0) };
        private TextBox txtCariAlamat = new() { PlaceholderText = "Filter Alamat...", Width = 150, Height = 30, Margin = new Padding(4, 0, 4, 0) };

        private DataGridView grid = new();
        private PemilikRepository repo = new();

        private Button btnTambah = new() { Text = "+ Tambah", BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White, AutoSize = true };
        private Button btnEdit = new() { Text = "✎ Edit", AutoSize = true };
        private Button btnHapus = new() { Text = "🗑 Hapus", ForeColor = Color.Red, AutoSize = true };
        private Button btnLihatTanah = new() { Text = "Lihat Tanah", BackColor = Color.SeaGreen, ForeColor = Color.White, AutoSize = true };

        private int? _selectedPemilikId;

        // --- SORT STATE ---
        private enum SortField { Nama, Nomor, Alamat }
        private SortField _activeSort = SortField.Nama; // default
        private bool _sortNamaAsc = true;
        private bool _sortNomorAsc = true;
        private bool _sortAlamatAsc = true;

        public PemilikPage()
        {
            BuildUI();
            LoadData();
        }

        void BuildUI()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.White;

            // =========================
            // 1) HEADER
            // =========================
            var headerContainer = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = Color.White,
                Padding = new Padding(20, 14, 20, 14)
            };

            var lblTitle = new Label
            {
                Text = "Daftar Pemilik / Wajib Iuran",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(64, 64, 64),
                TextAlign = ContentAlignment.MiddleLeft
            };
            headerContainer.Controls.Add(lblTitle);

            // =========================
            // 2) TOOLBAR & SEARCH
            // =========================
            var pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                BackColor = Color.WhiteSmoke,
                Padding = new Padding(20, 10, 20, 10)
            };

            var tlpMain = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };
            tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            tlpMain.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // Row 1: Buttons
            var flowButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            btnTambah.FlatStyle = FlatStyle.Flat;
            btnTambah.FlatAppearance.BorderSize = 0;
            btnEdit.FlatStyle = FlatStyle.Flat;
            btnEdit.FlatAppearance.BorderSize = 0;
            btnHapus.FlatStyle = FlatStyle.Flat;
            btnHapus.FlatAppearance.BorderSize = 0;
            btnLihatTanah.FlatStyle = FlatStyle.Flat;
            btnLihatTanah.FlatAppearance.BorderSize = 0;

            AddControlWithMargin(flowButtons, btnTambah);
            AddControlWithMargin(flowButtons, btnEdit);
            AddControlWithMargin(flowButtons, btnHapus);
            AddControlWithMargin(flowButtons, btnLihatTanah);

            tlpMain.Controls.Add(flowButtons, 0, 0);

            // Row 2: Search Filter
            var flowSearch = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(0, 8, 0, 0)
            };

            AddControlWithMargin(flowSearch, new Label
            {
                Text = "Cari:",
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9),
                Padding = new Padding(0, 4, 0, 0),
                Margin = new Padding(0, 0, 6, 0)
            });

            AddControlWithMargin(flowSearch, txtCariNama);
            AddControlWithMargin(flowSearch, txtCariNomor);
            AddControlWithMargin(flowSearch, txtCariAlamat);

            var btnReset = new Button {
                Text = "↺",
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 34,
                Height = 30,
                Margin = new Padding(6, 0, 0, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnReset.FlatAppearance.BorderSize = 0;

            btnReset.Click += (s, e) =>
            {
                txtCariNama.Clear();
                txtCariNomor.Clear();
                txtCariAlamat.Clear();

                // reset sort ke default
                _activeSort = SortField.Nama;
                _sortNamaAsc = true;
                _sortNomorAsc = true;
                _sortAlamatAsc = true;

                LoadData();
            };
            AddControlWithMargin(flowSearch, btnReset);

            tlpMain.Controls.Add(flowSearch, 0, 1);

            pnlToolbar.Controls.Add(tlpMain);

            // =========================
            // 3) CONTENT
            // =========================
            var pnlContent = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), BackColor = Color.White };

            SetupGrid();

            pnlContent.Controls.Add(grid);

            // =========================
            // ASSEMBLY
            // =========================
            Controls.Add(pnlContent);
            Controls.Add(pnlToolbar);
            Controls.Add(headerContainer);

            // ===== EVENTS =====
            btnTambah.Click += (s, e) => OpenInputForm(null);
            btnEdit.Click += (s, e) => EditSelected();
            btnHapus.Click += (s, e) => HapusSelected();

            btnLihatTanah.Click += (s, e) =>
            {
                if (_selectedPemilikId != null) OnLihatTanah?.Invoke(_selectedPemilikId.Value);
                else MessageBox.Show("Pilih pemilik terlebih dahulu.");
            };

            // Filter typing => reload, sort balik ke default "Nama ▲"
            EventHandler onSearch = (s, e) =>
            {
                _activeSort = SortField.Nama;
                _sortNamaAsc = true;
                LoadData();
            };
            txtCariNama.TextChanged += onSearch;
            txtCariNomor.TextChanged += onSearch;
            txtCariAlamat.TextChanged += onSearch;
        }

        void AddControlWithMargin(FlowLayoutPanel p, Control c)
        {
            if (c.Margin.All == 0) c.Margin = new Padding(3);
            p.Controls.Add(c);
        }

        void SetupGrid()
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoGenerateColumns = false;
            grid.RowTemplate.Height = 35;

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersHeight = 40;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);

            grid.Columns.Clear();

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Nama",
                DataPropertyName = "Nama",
                HeaderText = "Nama Pemilik",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "NomorWajibIuran",
                DataPropertyName = "NomorWajibIuran",
                HeaderText = "No. Wajib",
                Width = 150
            });

            grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "TempatTinggal",
                DataPropertyName = "TempatTinggal",
                HeaderText = "Alamat",
                Width = 200
            });

            var btnCol = new DataGridViewButtonColumn
            {
                Name = "Bukti",
                HeaderText = "Bukti",
                Text = "Lihat",
                UseColumnTextForButtonValue = true,
                Width = 70,
                FlatStyle = FlatStyle.Popup
            };
            grid.Columns.Add(btnCol);

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is Pemilik p)
                    _selectedPemilikId = p.PemilikId;
            };

            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Rows[e.RowIndex].DataBoundItem is Pemilik p)
                    OnLihatTanah?.Invoke(p.PemilikId);
            };

            grid.CellContentClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex] is DataGridViewButtonColumn)
                {
                    var p = grid.Rows[e.RowIndex].DataBoundItem as Pemilik;
                    BukaFileBukti(p);
                }
            };

            // Klik header untuk sort 3 kolom
            grid.ColumnHeaderMouseClick += (s, e) =>
            {
                if (e.ColumnIndex < 0) return;

                var col = grid.Columns[e.ColumnIndex];
                if (col == null) return;

                if (col.Name == "Nama")
                {
                    _activeSort = SortField.Nama;
                    SortAndRebind(SortField.Nama);
                }
                else if (col.Name == "NomorWajibIuran")
                {
                    _activeSort = SortField.Nomor;
                    SortAndRebind(SortField.Nomor);
                }
                else if (col.Name == "TempatTinggal")
                {
                    _activeSort = SortField.Alamat;
                    SortAndRebind(SortField.Alamat);
                }
            };
            grid.DataBindingComplete += (s, e) =>
            {
                // biar awal buka / setelah load data ga auto highlight row pertama
                grid.ClearSelection();
                grid.CurrentCell = null;
                _selectedPemilikId = null;
            };

        }

        void LoadData()
        {
            string fNama = txtCariNama.Text.Trim();
            string fNomor = txtCariNomor.Text.Trim();
            string fAlamat = txtCariAlamat.Text.Trim();

            var data = repo.GetByFilter(fNama, fNomor, fAlamat);

            // default: sort Nama ASC saat pertama buka / setelah filter
            data = data.OrderBy(x => x.Nama ?? "").ToList();

            grid.DataSource = data;

            UpdateSortHeaders(); 

            grid.ClearSelection();
            grid.CurrentCell = null;
            _selectedPemilikId = null;
        }

        void SortAndRebind(SortField field)
        {
            var list = grid.DataSource as System.Collections.Generic.List<Pemilik>;
            if (list == null) return;

            switch (field)
            {
                case SortField.Nama:
                    list = _sortNamaAsc
                        ? list.OrderBy(x => x.Nama ?? "").ToList()
                        : list.OrderByDescending(x => x.Nama ?? "").ToList();
                    _sortNamaAsc = !_sortNamaAsc;
                    break;

                case SortField.Nomor:
                    // kalau nomor ada teks, ini aman: "7" < "23" kalau string biasa bisa kebalik,
                    // jadi kita coba parse int dulu biar natural sort.
                    int ToInt(string? s) => int.TryParse(s, out var n) ? n : int.MaxValue;

                    list = _sortNomorAsc
                        ? list.OrderBy(x => ToInt(x.NomorWajibIuran)).ThenBy(x => x.Nama ?? "").ToList()
                        : list.OrderByDescending(x => ToInt(x.NomorWajibIuran)).ThenBy(x => x.Nama ?? "").ToList();
                    _sortNomorAsc = !_sortNomorAsc;
                    break;

                case SortField.Alamat:
                    list = _sortAlamatAsc
                        ? list.OrderBy(x => x.TempatTinggal ?? "").ThenBy(x => x.Nama ?? "").ToList()
                        : list.OrderByDescending(x => x.TempatTinggal ?? "").ThenBy(x => x.Nama ?? "").ToList();
                    _sortAlamatAsc = !_sortAlamatAsc;
                    break;
            }

            grid.DataSource = list;
            UpdateSortHeaders();
        }

        void UpdateSortHeaders()
        {
            if (grid.Columns["Nama"] != null) grid.Columns["Nama"].HeaderText = "Nama Pemilik";
            if (grid.Columns["NomorWajibIuran"] != null) grid.Columns["NomorWajibIuran"].HeaderText = "No. Wajib";
            if (grid.Columns["TempatTinggal"] != null) grid.Columns["TempatTinggal"].HeaderText = "Alamat";

            string Arrow(bool nextIsAsc) => nextIsAsc ? " ▼" : " ▲";

            if (_activeSort == SortField.Nama && grid.Columns["Nama"] != null)
                grid.Columns["Nama"].HeaderText = "Nama Pemilik" + Arrow(_sortNamaAsc);

            if (_activeSort == SortField.Nomor && grid.Columns["NomorWajibIuran"] != null)
                grid.Columns["NomorWajibIuran"].HeaderText = "No. Wajib" + Arrow(_sortNomorAsc);

            if (_activeSort == SortField.Alamat && grid.Columns["TempatTinggal"] != null)
                grid.Columns["TempatTinggal"].HeaderText = "Alamat" + Arrow(_sortAlamatAsc);
        }

        void BukaFileBukti(Pemilik? p)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.FileBukti))
            {
                MessageBox.Show("Belum ada bukti.");
                return;
            }

            var path = Path.Combine(Database.UploadDir, p.FileBukti);
            if (File.Exists(path))
                Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
            else
                MessageBox.Show("File bukti tidak ditemukan di folder uploads.");
        }

        void OpenInputForm(Pemilik? data)
        {
            using var f = new PemilikInputForm(data);
            if (f.ShowDialog() == DialogResult.OK)
            {
                if (data == null || f.Result.PemilikId <= 0) repo.Insert(f.Result);
                else repo.Update(f.Result);
                LoadData();
            }
        }

        void EditSelected()
        {
            if (grid.SelectedRows.Count > 0)
                OpenInputForm(grid.SelectedRows[0].DataBoundItem as Pemilik);
        }

        void HapusSelected()
        {
            if (_selectedPemilikId != null &&
                MessageBox.Show("Hapus data?", "Konfirmasi", MessageBoxButtons.YesNo) == DialogResult.Yes)
            {
                repo.Delete(_selectedPemilikId.Value);
                _selectedPemilikId = null;
                LoadData();
            }
        }
    }
}
