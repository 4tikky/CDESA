using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Forms;
using CDesaDesktop.Models;

namespace CDesaDesktop.Pages
{
    public class TanahPage : UserControl
    {
        private readonly TanahRepository repo = new();
        private int? _selectedTanahId = null;

        private readonly System.Windows.Forms.Timer _debounceTimer = new System.Windows.Forms.Timer { Interval = 350 };
        public Func<int, int?>? ResolvePemilikAktifId { get; set; }
        public Action<int, int>? NavigateToBukuC { get; set; }

        private readonly DataGridView grid = new();

        private TextBox txtCariNoPersil = new();
        private TextBox txtCariLokasi = new();
        private ComboBox cbFilterJenis = new();
        private ComboBox cbFilterAktif = new();
        private TextBox txtFilterKelas = new();

        private readonly BindingSource _bs = new BindingSource();
        private List<Tanah> _data = new();          // sumber data saat ini (untuk sort)
        private string _sortCol = "NoPersil";       // default sort
        private bool _sortAsc = true;

        private readonly Button btnBukuC = new()
        {
            Text = "📘 Buka Buku C",
            BackColor = Color.FromArgb(230, 245, 255)
        };

        private readonly Button btnRincian = new()
        {
            Text = "📄 Riwayat & Rincian",
            BackColor = Color.LightYellow
        };

        public TanahPage()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
            UpdateStyles();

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
                Text = "Daftar Tanah Desa (Persil)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(64, 64, 64),
                TextAlign = ContentAlignment.MiddleLeft
            };
            headerContainer.Controls.Add(lblTitle);

            // =========================
            // 2) TOOLBAR & FILTER (Unified)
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

            // Row 1: Action Buttons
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

            btnBukuC.FlatStyle = FlatStyle.Flat;
            btnBukuC.FlatAppearance.BorderSize = 0;
            btnBukuC.AutoSize = true;
            btnBukuC.Margin = new Padding(0, 0, 8, 0);

            btnRincian.FlatStyle = FlatStyle.Flat;
            btnRincian.FlatAppearance.BorderSize = 0;
            btnRincian.AutoSize = true;

            flowButtons.Controls.Add(btnBukuC);
            flowButtons.Controls.Add(btnRincian);

            tlpMain.Controls.Add(flowButtons, 0, 0);

            // Row 2: Filter Controls
            var flowFilter = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(0),
                Margin = new Padding(0, 8, 0, 0)
            };

            Label MakeLabel(string t) => new()
            {
                Text = t,
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Anchor = AnchorStyles.Left,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 6, 6, 0)
            };

            TextBox MakeTextBox(string placeholder, int width)
            {
                var tb = new TextBox
                {
                    PlaceholderText = placeholder,
                    AutoSize = false,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                    Size = new Size(width, 28),
                    Margin = new Padding(0, 2, 12, 0)
                };
                return tb;
            }

            ComboBox MakeCombo(int width)
            {
                var cb = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    AutoSize = false,
                    IntegralHeight = false,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Regular),
                    Size = new Size(width, 28),
                    Margin = new Padding(0, 2, 12, 0)
                };
                return cb;
            }

            var btnApply = new Button
            {
                Text = "Terapkan",
                AutoSize = true,
                Height = 28,
                Anchor = AnchorStyles.Left,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 2, 0, 0)
            };
            btnApply.FlatAppearance.BorderSize = 0;

            var btnReset = new Button
            {
                Text = "Reset",
                AutoSize = true,
                Height = 28,
                Anchor = AnchorStyles.Left,
                Margin = new Padding(6, 2, 0, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnReset.FlatAppearance.BorderSize = 0;

            txtCariNoPersil = MakeTextBox("No Persil / Huruf...", 170);
            txtCariLokasi = MakeTextBox("Lokasi...", 190);

            cbFilterJenis = MakeCombo(140);
            cbFilterJenis.Items.AddRange(new object[] { "", "SAWAH", "TANAH_KERING" });
            cbFilterJenis.SelectedIndex = 0;

            txtFilterKelas = MakeTextBox("Kelas...", 95);

            cbFilterAktif = MakeCombo(120);
            cbFilterAktif.Items.AddRange(new object[] { "", "Aktif", "Nonaktif" });
            cbFilterAktif.SelectedIndex = 1;

            flowFilter.Controls.Add(MakeLabel("No Persil:"));
            flowFilter.Controls.Add(txtCariNoPersil);

            flowFilter.Controls.Add(MakeLabel("Lokasi:"));
            flowFilter.Controls.Add(txtCariLokasi);

            flowFilter.Controls.Add(MakeLabel("Jenis:"));
            flowFilter.Controls.Add(cbFilterJenis);

            flowFilter.Controls.Add(MakeLabel("Kelas:"));
            flowFilter.Controls.Add(txtFilterKelas);

            flowFilter.Controls.Add(MakeLabel("Status:"));
            flowFilter.Controls.Add(cbFilterAktif);

            flowFilter.Controls.Add(btnApply);
            flowFilter.Controls.Add(btnReset);

            tlpMain.Controls.Add(flowFilter, 0, 1);

            pnlToolbar.Controls.Add(tlpMain);

            // =========================
            // 3) GRID
            // =========================
            var pnlGrid = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20), BackColor = Color.White };

            grid.Dock = DockStyle.Fill;
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;

            grid.ReadOnly = true;
            grid.AutoGenerateColumns = true;
            grid.DataSource = _bs;

            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;

            grid.AllowUserToOrderColumns = true;
            grid.AllowUserToResizeColumns = true;

            // ✅ biar tabel melebar sampai pojok kanan
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.ScrollBars = ScrollBars.Both;

            // Header styling
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 235, 235);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            grid.ColumnHeadersHeight = 42;

            // Setelah binding, rapihin kolom + hilangkan highlight
            grid.DataBindingComplete += (s, e) =>
            {
                ApplyColumnLayout();
                ClearSelectionState();
            };

            // Klik row
            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (grid.Rows[e.RowIndex].DataBoundItem is Tanah t)
                    _selectedTanahId = t.TanahId;
            };

            // Double click buka Buku C
            grid.CellDoubleClick += (s, e) => OpenBukuCFromSelected();

            // Klik header untuk sorting
            grid.ColumnHeaderMouseClick += (s, e) =>
            {
                if (e.ColumnIndex < 0) return;

                var col = grid.Columns[e.ColumnIndex];
                if (col == null || !col.Visible) return;

                if (_sortCol == col.Name) _sortAsc = !_sortAsc;
                else { _sortCol = col.Name; _sortAsc = true; }

                ApplySortAndRebind();
                UpdateSortGlyphs();
            };

            pnlGrid.Controls.Add(grid);

            Controls.Add(pnlGrid);
            Controls.Add(pnlToolbar);
            Controls.Add(headerContainer);

            // Buttons
            btnRincian.Click += (s, e) => OpenDetail();
            btnBukuC.Click += (s, e) => OpenBukuCFromSelected();

            // Debounce
            _debounceTimer.Tick += (s, e) =>
            {
                _debounceTimer.Stop();
                LoadData();
            };

            void TriggerDebounce()
            {
                _debounceTimer.Stop();
                _debounceTimer.Start();
            }

            txtCariNoPersil.TextChanged += (s, e) => TriggerDebounce();
            txtCariLokasi.TextChanged += (s, e) => TriggerDebounce();
            txtFilterKelas.TextChanged += (s, e) => TriggerDebounce();

            cbFilterJenis.SelectedIndexChanged += (s, e) => LoadData();
            cbFilterAktif.SelectedIndexChanged += (s, e) => LoadData();

            btnApply.Click += (s, e) => { _debounceTimer.Stop(); LoadData(); };
            btnReset.Click += (s, e) => DoReset();

            void AttachKeyBehavior(Control ctl)
            {
                ctl.KeyDown += (s, e) =>
                {
                    if (e.KeyCode == Keys.Enter)
                    {
                        _debounceTimer.Stop();
                        LoadData();
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                    }
                    else if (e.KeyCode == Keys.Escape)
                    {
                        DoReset();
                        e.Handled = true;
                        e.SuppressKeyPress = true;
                    }
                };
            }

            AttachKeyBehavior(txtCariNoPersil);
            AttachKeyBehavior(txtCariLokasi);
            AttachKeyBehavior(txtFilterKelas);
        }

        void DoReset()
        {
            _debounceTimer.Stop();

            txtCariNoPersil.Text = "";
            txtCariLokasi.Text = "";
            txtFilterKelas.Text = "";

            cbFilterJenis.SelectedIndex = 0;
            cbFilterAktif.SelectedIndex = 1;

            _sortCol = "NoPersil";
            _sortAsc = true;

            LoadData();
        }

        void LoadData()
        {
            string? noPersil = string.IsNullOrWhiteSpace(txtCariNoPersil.Text) ? null : txtCariNoPersil.Text.Trim();
            string? lokasi = string.IsNullOrWhiteSpace(txtCariLokasi.Text) ? null : txtCariLokasi.Text.Trim();

            string? jenis = string.IsNullOrWhiteSpace(cbFilterJenis.Text) ? null : cbFilterJenis.Text.Trim();
            string? kelas = string.IsNullOrWhiteSpace(txtFilterKelas.Text) ? null : txtFilterKelas.Text.Trim();

            int? aktif = null;
            if (cbFilterAktif.Text == "Aktif") aktif = 1;
            else if (cbFilterAktif.Text == "Nonaktif") aktif = 0;

            _data = repo.GetAll(noPersil, lokasi, jenis, kelas, aktif);

            ApplySortAndRebind();
            UpdateSortGlyphs();
        }

        void ApplySortAndRebind()
        {
            if (_data == null) return;

            Func<Tanah, object?> key = _sortCol switch
            {
                "JenisTanah" => x => x.JenisTanah ?? "",
                "NoPersil" => x => x.NoPersil ?? "",
                "KelasDesa" => x => x.KelasDesa ?? "",
                "LuasHa" => x => x.LuasHa,
                "LuasDa" => x => x.LuasDa,
                "IuranR" => x => x.IuranR,
                "IuranS" => x => x.IuranS,
                "LokasiKeterangan" => x => x.LokasiKeterangan ?? "",
                _ => x => x.NoPersil ?? ""
            };

            var sorted = _sortAsc ? _data.OrderBy(key).ToList()
                                  : _data.OrderByDescending(key).ToList();

            _bs.DataSource = sorted;
            ClearSelectionState();
        }

        void ApplyColumnLayout()
        {
            // hide yang gak dipakai
            Hide("TanahId");
            Hide("Aktif");
            Hide("IuranHa"); Hide("IuranDa");
            Hide("CreatedAt"); Hide("UpdatedAt");

            // header text (pendekin biar gak kepotong)
            SetHeader("JenisTanah", "Jenis");
            SetHeader("NoPersil", "No Persil");
            SetHeader("KelasDesa", "Kelas Desa");
            SetHeader("LuasHa", "Luas (Ha)");
            SetHeader("LuasDa", "Luas (da)");
            SetHeader("IuranR", "Iuran (R)");
            SetHeader("IuranS", "Iuran (S)");
            SetHeader("LokasiKeterangan", "Lokasi");

            // ✅ bagi lebar kolom: Lokasi paling besar biar gak ketutupan
            SetWeight("JenisTanah", 12);
            SetWeight("NoPersil", 12);
            SetWeight("KelasDesa", 10);
            SetWeight("LuasHa", 8);
            SetWeight("LuasDa", 8);
            SetWeight("IuranR", 10);
            SetWeight("IuranS", 10);
            SetWeight("LokasiKeterangan", 30);

            // pastikan fill tetap aktif
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        void SetHeader(string col, string text)
        {
            if (grid.Columns[col] != null)
                grid.Columns[col].HeaderText = text;
        }

        void SetWeight(string col, float weight)
        {
            if (grid.Columns[col] == null) return;
            grid.Columns[col].FillWeight = weight;
            grid.Columns[col].MinimumWidth = 70;
        }

        void Hide(string col)
        {
            if (grid.Columns[col] != null)
                grid.Columns[col].Visible = false;
        }

        void ClearSelectionState()
        {
            grid.ClearSelection();
            grid.CurrentCell = null;
            _selectedTanahId = null;
        }

        void UpdateSortGlyphs()
        {
            foreach (DataGridViewColumn c in grid.Columns)
                c.HeaderCell.SortGlyphDirection = SortOrder.None;

            if (string.IsNullOrEmpty(_sortCol)) return;
            if (grid.Columns[_sortCol] == null) return;

            grid.Columns[_sortCol].HeaderCell.SortGlyphDirection =
                _sortAsc ? SortOrder.Ascending : SortOrder.Descending;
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
                using var f = new TanahDetailForm(row);
                f.ShowDialog();
            }
        }

        void OpenBukuCFromSelected()
        {
            if (_selectedTanahId == null)
            {
                MessageBox.Show("Pilih tanah di tabel dulu.");
                return;
            }

            if (ResolvePemilikAktifId == null || NavigateToBukuC == null)
            {
                MessageBox.Show("TanahPage belum dikonfigurasi untuk navigasi ke Buku C.");
                return;
            }

            int? pemilikId = ResolvePemilikAktifId(_selectedTanahId.Value);
            if (pemilikId == null)
            {
                MessageBox.Show("Tanah ini belum punya pemilik aktif.");
                return;
            }

            NavigateToBukuC(pemilikId.Value, _selectedTanahId.Value);
        }
    }
}
