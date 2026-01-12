using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Drawing.Printing;
using CDesaDesktop.Data;
using CDesaDesktop.Models;
using CDesaDesktop.Forms;
using CDesaDesktop.Printing;

namespace CDesaDesktop.Pages
{
    public class BukuCPage : UserControl
    {
        private readonly PemilikRepository pemilikRepo = new();
        private readonly KepemilikanRepository kepRepo = new();

        private int? _selectedPemilikId = null;
        private int? _selectedTanahId = null;
        private string? _selectedPemilikFileBukti = null;

        private List<BukuCRow> _printSawah = new();
        private List<BukuCRow> _printKering = new();

        private int? _pendingSelectTanahId = null;

        Button btnTambahTanah = new() { Text = "+ Tambah Tanah" };
        Button btnEditTanah = new() { Text = "✏️ Edit Tanah" };
        Button btnLihatBukti = new() { Text = "📄 Lihat Bukti" };
        Button btnPrintBukti = new() { Text = "🖨️ Print Bukti Asli" };
        Button btnPrintLetterC = new() { Text = "🖨️ Print PDF Letter C" };

        ComboBox cbPemilik = new();
        TextBox txtNo = new();
        TextBox txtTempat = new();
        Button btnMutasi = new();

        SplitContainer split = new();
        DataGridView gridSawah = new();
        DataGridView gridKering = new();

        public BukuCPage()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();

            Dock = DockStyle.Fill;
            BuildUI();
            LoadPemilik();
        }

        public void BukaPemilik(int pemilikId)
        {
            if (!IsHandleCreated)
            {
                HandleCreated += (_, __) => BukaPemilik(pemilikId);
                return;
            }
            cbPemilik.SelectedValue = pemilikId;
        }

        public void BukaPemilikDanSorotTanah(int pemilikId, int tanahId)
        {
            _pendingSelectTanahId = tanahId;

            if (!IsHandleCreated)
            {
                HandleCreated += (_, __) => BukaPemilikDanSorotTanah(pemilikId, tanahId);
                return;
            }

            cbPemilik.SelectedValue = pemilikId;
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
                Text = "Buku C - CDesa (Desa Deyangan)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(64, 64, 64),
                TextAlign = ContentAlignment.MiddleLeft
            };
            headerContainer.Controls.Add(lblTitle);

            // =========================
            // 2) TOOLBAR & CONTROLS
            // =========================
            var pnlToolbar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.WhiteSmoke,
                Padding = new Padding(20, 6, 20, 6)
            };

            // Buttons & controls row
            var tlpToolbar = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 12,
                RowCount = 1,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            // Tinggi baris seragam biar label sejajar dengan input
            tlpToolbar.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            // Label kolom dibuat AutoSize supaya tidak kepotong (DPI scaling)
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            tlpToolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));

            var lblPemilik = new Label
            {
                Text = "Nama Wajib - Iuran",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 6, 8, 0)
            };

            cbPemilik.Dock = DockStyle.Fill;
            cbPemilik.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPemilik.IntegralHeight = false;
            cbPemilik.Margin = new Padding(0, 2, 12, 0);
            cbPemilik.SelectedIndexChanged += (s, e) => OnPemilikChanged();

            var lblNo = new Label
            {
                Text = "No",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 6, 8, 0)
            };

            txtNo.Dock = DockStyle.Fill;
            txtNo.ReadOnly = true;
            txtNo.Margin = new Padding(0, 2, 12, 0);

            var lblTempat = new Label
            {
                Text = "Tempat",
                AutoSize = true,
                Anchor = AnchorStyles.Left,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 6, 8, 0)
            };

            txtTempat.Dock = DockStyle.Fill;
            txtTempat.ReadOnly = true;
            txtTempat.Margin = new Padding(0, 2, 12, 0);

            btnMutasi.Text = "Mutasi";
            btnMutasi.Dock = DockStyle.Fill;
            btnMutasi.Enabled = false;
            btnMutasi.BackColor = Color.FromArgb(255, 240, 240);
            btnMutasi.FlatStyle = FlatStyle.Flat;
            btnMutasi.FlatAppearance.BorderSize = 0;
            btnMutasi.Margin = new Padding(2);
            btnMutasi.Click += (s, e) => DoMutasi();

            btnTambahTanah.Text = "+ Tambah";
            btnTambahTanah.Dock = DockStyle.Fill;
            btnTambahTanah.Enabled = false;
            btnTambahTanah.FlatStyle = FlatStyle.Flat;
            btnTambahTanah.FlatAppearance.BorderSize = 0;
            btnTambahTanah.Margin = new Padding(2);
            btnTambahTanah.Click += (s, e) => DoTambahTanah();

            btnEditTanah.Text = "✏ Edit";
            btnEditTanah.Dock = DockStyle.Fill;
            btnEditTanah.Enabled = false;
            btnEditTanah.BackColor = Color.FromArgb(255, 250, 205);
            btnEditTanah.FlatStyle = FlatStyle.Flat;
            btnEditTanah.FlatAppearance.BorderSize = 0;
            btnEditTanah.Margin = new Padding(2);
            btnEditTanah.Click += (s, e) => DoEditTanah();

            btnLihatBukti.Text = "📄 Lihat";
            btnLihatBukti.Dock = DockStyle.Fill;
            btnLihatBukti.Enabled = false;
            btnLihatBukti.BackColor = Color.FromArgb(235, 245, 255);
            btnLihatBukti.FlatStyle = FlatStyle.Flat;
            btnLihatBukti.FlatAppearance.BorderSize = 0;
            btnLihatBukti.Margin = new Padding(2);
            btnLihatBukti.Click += (s, e) => DoLihatBukti();

            btnPrintBukti.Dock = DockStyle.Fill;
            btnPrintBukti.Enabled = false;
            btnPrintBukti.BackColor = Color.FromArgb(245, 245, 245);
            btnPrintBukti.FlatStyle = FlatStyle.Flat;
            btnPrintBukti.FlatAppearance.BorderSize = 0;
            btnPrintBukti.Margin = new Padding(2);
            btnPrintBukti.Click += (s, e) => DoPrintBuktiAsli();

            btnPrintLetterC.Dock = DockStyle.Fill;
            btnPrintLetterC.Enabled = false;
            btnPrintLetterC.BackColor = Color.FromArgb(245, 245, 245);
            btnPrintLetterC.FlatStyle = FlatStyle.Flat;
            btnPrintLetterC.FlatAppearance.BorderSize = 0;
            btnPrintLetterC.Margin = new Padding(2);
            btnPrintLetterC.Click += (s, e) => DoPrintLetterC();

            tlpToolbar.Controls.Add(lblPemilik, 0, 0);
            tlpToolbar.Controls.Add(cbPemilik, 1, 0);
            tlpToolbar.Controls.Add(lblNo, 2, 0);
            tlpToolbar.Controls.Add(txtNo, 3, 0);
            tlpToolbar.Controls.Add(lblTempat, 4, 0);
            tlpToolbar.Controls.Add(txtTempat, 5, 0);
            tlpToolbar.Controls.Add(btnTambahTanah, 6, 0);
            tlpToolbar.Controls.Add(btnEditTanah, 7, 0);
            tlpToolbar.Controls.Add(btnLihatBukti, 8, 0);
            tlpToolbar.Controls.Add(btnPrintBukti, 9, 0);
            tlpToolbar.Controls.Add(btnPrintLetterC, 10, 0);
            tlpToolbar.Controls.Add(btnMutasi, 11, 0);

            pnlToolbar.Controls.Add(tlpToolbar);

            // =========================
            // 3) CONTENT
            // =========================
            var pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(20)
            };

            split.Dock = DockStyle.Fill;
            split.Orientation = Orientation.Horizontal;
            split.SplitterWidth = 8;
            split.BackColor = Color.WhiteSmoke;

            var gbSawah = new GroupBox { Text = "DATA SAWAH", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            gbSawah.Padding = new Padding(5, 20, 5, 5);
            SetupGridBukuC(gridSawah);
            gbSawah.Controls.Add(gridSawah);

            var gbKering = new GroupBox { Text = "DATA TANAH KERING", Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            gbKering.Padding = new Padding(5, 20, 5, 5);
            SetupGridBukuC(gridKering);
            gbKering.Controls.Add(gridKering);

            split.Panel1.Controls.Add(gbSawah);
            split.Panel2.Controls.Add(gbKering);

            pnlContent.Controls.Add(split);

            // =========================
            // ASSEMBLY
            // =========================
            Controls.Add(pnlContent);
            Controls.Add(pnlToolbar);
            Controls.Add(headerContainer);
        }

        void SetupGridBukuC(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.FixedSingle;

            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.AutoGenerateColumns = false;

            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(230, 230, 230);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Regular);
            grid.ColumnHeadersHeight = 35;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9);

            // Garis kotak (gridlines) lebih tegas
            grid.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.GridColor = Color.DarkGray;

            grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Persil", DataPropertyName = "NoPersil", FillWeight = 15 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kelas Desa", DataPropertyName = "Kelas", FillWeight = 10 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Luas (Ha)", DataPropertyName = "LuasHa", FillWeight = 10 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Luas (da)", DataPropertyName = "LuasDa", FillWeight = 8 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Iuran (R)", DataPropertyName = "IuranR", FillWeight = 15 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Iuran (S)", DataPropertyName = "IuranS", FillWeight = 15 });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sebab & Tgl Perubahan", DataPropertyName = "Perubahan", FillWeight = 40 });

            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TanahId", DataPropertyName = "TanahId", Visible = false });

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (grid.Rows[e.RowIndex].DataBoundItem is BukuCRow item)
                {
                    _selectedTanahId = item.TanahId;
                    bool canAct = _selectedPemilikId != null && _selectedTanahId != null;
                    btnEditTanah.Enabled = canAct;
                    btnMutasi.Enabled = canAct;
                }
            };
        }

        void LoadPemilik()
        {
            var list = pemilikRepo.GetAll();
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
            _selectedPemilikFileBukti = p.FileBukti;

            btnTambahTanah.Enabled = true;
            btnEditTanah.Enabled = false;
            btnMutasi.Enabled = false;
            btnLihatBukti.Enabled = true;
            btnPrintBukti.Enabled = true;
            btnPrintLetterC.Enabled = true;

            txtNo.Text = p.NomorWajibIuran ?? "";
            txtTempat.Text = p.TempatTinggal ?? "";

            var listSawah = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "SAWAH");
            var listKering = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "TANAH_KERING");

            _printSawah = listSawah;
            _printKering = listKering;

            gridSawah.DataSource = listSawah;
            gridKering.DataSource = listKering;

            bool adaSawah = listSawah.Count > 0;
            bool adaKering = listKering.Count > 0;

            split.Panel1Collapsed = false;
            split.Panel2Collapsed = false;

            if (adaSawah && adaKering)
            {
                BeginInvoke(new Action(() => split.SplitterDistance = split.Height / 2));
            }
            else if (adaSawah && !adaKering)
            {
                split.Panel2Collapsed = true;
            }
            else if (!adaSawah && adaKering)
            {
                split.Panel1Collapsed = true;
            }

            gridSawah.ClearSelection();
            gridSawah.CurrentCell = null;
            gridKering.ClearSelection();
            gridKering.CurrentCell = null;

            BeginInvoke(new Action(() => ApplyPendingSelectTanah()));
        }

        void DoTambahTanah()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik terlebih dahulu.");
                return;
            }

            using var f = new TanahInputForm(_selectedPemilikId.Value);
            if (f.ShowDialog() == DialogResult.OK)
                OnPemilikChanged();
        }

        void DoLihatBukti()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik terlebih dahulu.");
                return;
            }

            var file = _selectedPemilikFileBukti;
            if (string.IsNullOrWhiteSpace(file))
            {
                MessageBox.Show("Tidak ada bukti yang tersimpan untuk pemilik ini.");
                return;
            }

            string path = file;
            if (!Path.IsPathRooted(path))
            {
                var uploads = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uploads");
                path = Path.Combine(uploads, file);
            }

            if (!File.Exists(path))
            {
                MessageBox.Show($"File bukti tidak ditemukan: {path}");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Gagal membuka bukti: {ex.Message}");
            }
        }

        void DoPrintBuktiAsli()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik terlebih dahulu.");
                return;
            }

            var file = _selectedPemilikFileBukti;
            if (string.IsNullOrWhiteSpace(file))
            {
                MessageBox.Show("Tidak ada file bukti yang bisa dicetak.");
                return;
            }

            string path = file;
            if (!Path.IsPathRooted(path))
            {
                var uploads = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "uploads");
                path = Path.Combine(uploads, file);
            }

            if (!File.Exists(path))
            {
                MessageBox.Show($"File bukti tidak ditemukan: {path}");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = path,
                    Verb = "print",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Gagal mencetak bukti: {ex.Message}");
            }
        }

        void DoPrintLetterC()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik terlebih dahulu.");
                return;
            }

            if (cbPemilik.SelectedItem is not Pemilik pemilik)
            {
                MessageBox.Show("Data pemilik tidak ditemukan.");
                return;
            }

            if ((_printSawah?.Count ?? 0) == 0 && (_printKering?.Count ?? 0) == 0)
            {
                MessageBox.Show("Tidak ada data tanah untuk dicetak.");
                return;
            }

            LetterCPdfGenerator.GenerateAndOpen(
                pemilik,
                _printSawah ?? new(),
                _printKering ?? new(),
                DateTime.Now
            );
        }

        void DoEditTanah()
        {
            if (_selectedTanahId == null)
            {
                MessageBox.Show("Pilih tanah di tabel terlebih dahulu.");
                return;
            }

            var tanahRepo = new TanahRepository();
            var tanah = tanahRepo.GetAll().FirstOrDefault(t => t.TanahId == _selectedTanahId.Value);
            
            if (tanah == null)
            {
                MessageBox.Show("Data tanah tidak ditemukan.");
                return;
            }

            using var f = new TanahInputForm(tanah);
            if (f.ShowDialog() == DialogResult.OK)
                OnPemilikChanged();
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
                kepRepo.Mutasi(
                    tanahId: _selectedTanahId.Value,
                    pemilikBaruId: f.PemilikBaruId,
                    tanggal: f.Tanggal,
                    sebab: f.Sebab,
                    fileBukti: f.FileBukti ?? ""
                );

                MessageBox.Show("Mutasi berhasil!");
                OnPemilikChanged();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal Mutasi: " + ex.Message);
            }
        }

        private bool TrySelectTanahInGrid(DataGridView grid, int tanahId)
        {
            foreach (DataGridViewRow r in grid.Rows)
            {
                if (r.DataBoundItem is BukuCRow item && item.TanahId == tanahId)
                {
                    grid.ClearSelection();
                    r.Selected = true;

                    if (r.Cells.Count > 0)
                        grid.CurrentCell = r.Cells[0];

                    try { grid.FirstDisplayedScrollingRowIndex = Math.Max(0, r.Index); }
                    catch { /* ignore */ }

                    _selectedTanahId = tanahId;
                    bool canAct = _selectedPemilikId != null && _selectedTanahId != null;
                    btnEditTanah.Enabled = canAct;
                    btnMutasi.Enabled = canAct;
                    return true;
                }
            }
            return false;
        }

        private void ApplyPendingSelectTanah()
        {
            if (_pendingSelectTanahId == null) return;

            int tanahId = _pendingSelectTanahId.Value;
            _pendingSelectTanahId = null;

            if (!TrySelectTanahInGrid(gridSawah, tanahId))
                TrySelectTanahInGrid(gridKering, tanahId);
        }
    }
}
