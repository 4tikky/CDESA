using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class BukuCForm : Form
    {
        private readonly KepemilikanRepository kepRepo = new();
        private readonly PemilikRepository pemilikRepo = new();

        Button btnMutasi = new() { Text = "Mutasi / Pindah Tangan" };
        Button btnTambahTanah = new() { Text = "+ Tambah Tanah" };
        Button btnHubungkanTanah = new() { Text = "+ Hubungkan Tanah" };

        private int? _selectedTanahId = null;
        private int? _selectedPemilikId = null;

        ComboBox cbPemilik = new();
        TextBox txtNoWajib = new();
        TextBox txtTempat = new();

        DataGridView gridSawah = new();
        DataGridView gridKering = new();

        // kalau dibuka dari PemilikForm, kita bisa "lock" pemilik
        private bool _lockPemilik = false;

        public BukuCForm()
        {
            InitBase();
            BuildUI();
            LoadPemilik();
        }

        public BukuCForm(int pemilikId)
        {
            InitBase();
            BuildUI();

            _lockPemilik = true;         // kunci pemilik
            LoadPemilik(pemilikId);      // set selected pemilik & load tanah
        }

        void InitBase()
        {
            Text = "Buku C - CDesa (Desa Deyangan)";
            Width = 1200;
            Height = 650;
            StartPosition = FormStartPosition.CenterParent;
        }

        void BuildUI()
        {
            var lbl = new Label
            {
                Text = "Buku C - CDesa (Desa Deyangan)",
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 12, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };
            Controls.Add(lbl);

            // ===== HEADER =====
            var header = new Panel { Dock = DockStyle.Top, Height = 90 };

            // tombol kanan
            btnMutasi.Width = 170; btnMutasi.Height = 35;
            btnMutasi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMutasi.Enabled = false;
            btnMutasi.Click += (s, e) => OpenMutasi();

            btnTambahTanah.Width = 130; btnTambahTanah.Height = 35;
            btnTambahTanah.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnTambahTanah.Enabled = false;
            btnTambahTanah.Click += (s, e) => AddTanahBaru();

            btnHubungkanTanah.Width = 150; btnHubungkanTanah.Height = 35;
            btnHubungkanTanah.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnHubungkanTanah.Enabled = false;
            btnHubungkanTanah.Click += (s, e) => HubungkanTanah();

            // posisi (manual)
            header.Resize += (s, e) =>
            {
                int right = header.ClientSize.Width - 10;
                btnMutasi.Left = right - btnMutasi.Width; right -= (btnMutasi.Width + 8);
                btnHubungkanTanah.Left = right - btnHubungkanTanah.Width; right -= (btnHubungkanTanah.Width + 8);
                btnTambahTanah.Left = right - btnTambahTanah.Width;
                btnMutasi.Top = btnHubungkanTanah.Top = btnTambahTanah.Top = 10;
            };

            header.Controls.AddRange(new Control[] { btnTambahTanah, btnHubungkanTanah, btnMutasi });

            var lblPemilik = new Label { Text = "Nama Wajib - Iuran", Left = 10, Top = 15, Width = 140 };
            cbPemilik.Left = 160; cbPemilik.Top = 10; cbPemilik.Width = 480;
            cbPemilik.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPemilik.SelectedIndexChanged += (s, e) => OnPemilikChanged();

            var lblNo = new Label { Text = "No", Left = 10, Top = 55, Width = 140 };
            txtNoWajib.Left = 160; txtNoWajib.Top = 50; txtNoWajib.Width = 150;
            txtNoWajib.ReadOnly = true;

            var lblTempat = new Label { Text = "Tempat Tinggal", Left = 330, Top = 55, Width = 100 };
            txtTempat.Left = 440; txtTempat.Top = 50; txtTempat.Width = 200;
            txtTempat.ReadOnly = true;

            header.Controls.AddRange(new Control[] { lblPemilik, cbPemilik, lblNo, txtNoWajib, lblTempat, txtTempat });

            // ===== BODY: SAWAH | TANAH KERING =====
            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterDistance = 620
            };

            var gbSawah = new GroupBox { Text = "SAWAH", Dock = DockStyle.Fill };
            SetupGridBukuC(gridSawah);
            gbSawah.Controls.Add(gridSawah);

            var gbKering = new GroupBox { Text = "TANAH KERING", Dock = DockStyle.Fill };
            SetupGridBukuC(gridKering);
            gbKering.Controls.Add(gridKering);

            split.Panel1.Controls.Add(gbSawah);
            split.Panel2.Controls.Add(gbKering);

            Controls.Add(split);
            Controls.Add(header);
        }

        void SetupGridBukuC(DataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No Persil & Huruf bagian Persil", DataPropertyName = "NoPersil" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kelas", DataPropertyName = "Kelas" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Luas (Ha)", DataPropertyName = "LuasHa" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "da", DataPropertyName = "LuasDa" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "R", DataPropertyName = "LuasR" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "S", DataPropertyName = "LuasS" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Iuran (Rp)", DataPropertyName = "IuranR" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sebab & Tgl Perubahan", DataPropertyName = "Perubahan" });

            grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "TanahId", HeaderText = "TanahId", DataPropertyName = "TanahId", Visible = false });

            grid.CellClick += (s, e) => PickTanah(grid, e);
        }

        void PickTanah(DataGridView g, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (g.Rows[e.RowIndex].DataBoundItem is BukuCRow row)
            {
                _selectedTanahId = row.TanahId;
                btnMutasi.Enabled = true;
            }
        }

        // Load pemilik normal (dari menu)
        void LoadPemilik()
        {
            var list = pemilikRepo.GetAll();
            cbPemilik.DataSource = list;
            cbPemilik.DisplayMember = "Nama";
            cbPemilik.ValueMember = "PemilikId";
        }

        // Load pemilik dan langsung select pemilik tertentu (dari PemilikForm)
        void LoadPemilik(int pemilikIdToSelect)
        {
            var list = pemilikRepo.GetAll();
            cbPemilik.DataSource = list;
            cbPemilik.DisplayMember = "Nama";
            cbPemilik.ValueMember = "PemilikId";

            cbPemilik.SelectedValue = pemilikIdToSelect;
            cbPemilik.Enabled = !_lockPemilik; // kalau lock, ga bisa ganti pemilik
            OnPemilikChanged();
        }

        void OnPemilikChanged()
        {
            if (cbPemilik.SelectedItem is not Pemilik p) return;

            _selectedPemilikId = p.PemilikId;
            txtNoWajib.Text = p.NomorWajibIuran ?? "";
            txtTempat.Text = p.TempatTinggal ?? "";

            _selectedTanahId = null;
            btnMutasi.Enabled = false;

            btnTambahTanah.Enabled = true;
            btnHubungkanTanah.Enabled = true;

            RefreshGridTanah();
        }

        void RefreshGridTanah()
        {
            if (_selectedPemilikId == null) return;

            gridSawah.DataSource = kepRepo.GetTanahAktifByPemilik(_selectedPemilikId.Value, "SAWAH");
            gridKering.DataSource = kepRepo.GetTanahAktifByPemilik(_selectedPemilikId.Value, "TANAH_KERING");
        }

        // ✅ Tambah Tanah (langsung nyantol ke pemilik ini)
        void AddTanahBaru()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik dulu.");
                return;
            }

            using var f = new TanahInputForm(_selectedPemilikId.Value);
            if (f.ShowDialog() == DialogResult.OK)
            {
                RefreshGridTanah();
            }
        }

        // ✅ Hubungkan Tanah yang sudah ada (hanya kalau tanah belum punya pemilik aktif)
        void HubungkanTanah()
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih pemilik dulu.");
                return;
            }

            using var pick = new SelectTanahForm();
            if (pick.ShowDialog() != DialogResult.OK) return;
            if (pick.SelectedTanahId == null) return;

            try
            {
                kepRepo.AttachIfVacant(
                    tanahId: pick.SelectedTanahId.Value,
                    pemilikId: _selectedPemilikId.Value,
                    tanggalMulai: DateTime.Now.ToString("yyyy-MM-dd"),
                    keterangan: "Pengaitan dari Buku C",
                    fileBukti: ""
                );

                MessageBox.Show("Berhasil menghubungkan tanah ke pemilik ini.");
                RefreshGridTanah();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal: " + ex.Message);
            }
        }

        void OpenMutasi()
        {
            if (_selectedPemilikId == null || _selectedTanahId == null)
            {
                MessageBox.Show("Pilih pemilik dan pilih salah satu tanah di tabel.");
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

                MessageBox.Show("Mutasi berhasil.");
                RefreshGridTanah();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal: " + ex.Message);
            }
        }
    }
}
