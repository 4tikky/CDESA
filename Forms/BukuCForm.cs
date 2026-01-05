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
        private readonly TanahRepository tanahRepo = new();
        private readonly PemilikRepository pemilikRepo = new();

        Button btnMutasi = new() { Text = "Mutasi / Pindah Tangan" };
        private int? _selectedTanahId = null;
        private int? _selectedPemilikId = null; // Tambahan untuk simpan ID pemilik terpilih
        
        ComboBox cbPemilik = new();
        TextBox txtNoWajib = new();
        TextBox txtTempat = new();

        DataGridView gridSawah = new();
        DataGridView gridKering = new();

        public BukuCForm()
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

            BuildUI();
            LoadPemilik();
        }

        void BuildUI()
        {
            // ===== HEADER =====
            var header = new Panel { Dock = DockStyle.Top, Height = 85 };

            // Tombol Mutasi
            btnMutasi.Left = 900; btnMutasi.Top = 10; btnMutasi.Width = 170; btnMutasi.Height = 35;
            btnMutasi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnMutasi.Enabled = false; // Disable dulu sebelum pilih tanah
            btnMutasi.Click += (s, e) => OpenMutasi();
            header.Controls.Add(btnMutasi);

            var lblPemilik = new Label { Text = "Nama Wajib - Iuran", Left = 10, Top = 15, Width = 140 };
            cbPemilik.Left = 160; cbPemilik.Top = 10; cbPemilik.Width = 480;
            cbPemilik.DropDownStyle = ComboBoxStyle.DropDownList;
            cbPemilik.SelectedIndexChanged += (s, e) => OnPemilikChanged();

            var lblNo = new Label { Text = "No", Left = 10, Top = 50, Width = 140 };
            txtNoWajib.Left = 160; txtNoWajib.Top = 45; txtNoWajib.Width = 150;
            txtNoWajib.ReadOnly = true;

            var lblTempat = new Label { Text = "Tempat Tinggal", Left = 330, Top = 50, Width = 100 };
            txtTempat.Left = 440; txtTempat.Top = 45; txtTempat.Width = 200;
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

            // PERBAIKAN: Gunakan DataPropertyName agar data muncul
            grid.Columns.Clear();
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No Persil", DataPropertyName = "NoPersil" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Huruf", DataPropertyName = "Huruf" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Kelas", DataPropertyName = "Kelas" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Luas (Ha)", DataPropertyName = "LuasHa" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "da", DataPropertyName = "LuasDa" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "R", DataPropertyName = "LuasR" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "S", DataPropertyName = "LuasS" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Iuran (Rp)", DataPropertyName = "IuranR" });
            grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Sebab & Tgl Perubahan", DataPropertyName = "Perubahan" });
            
            // Kolom Hidden ID
            grid.Columns.Add(new DataGridViewTextBoxColumn { Name="TanahId", HeaderText="TanahId", DataPropertyName="TanahId", Visible=false });

            // PERBAIKAN UTAMA: Event handler dimasukkan ke dalam method ini, bukan menggantung di class
            grid.CellClick += (s, e) => PickTanah(grid, e);
        }

        void PickTanah(DataGridView g, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            // Pastikan row terikat ke object model yang benar
            if (g.Rows[e.RowIndex].DataBoundItem is BukuCRow row)
            {
                _selectedTanahId = row.TanahId;
                btnMutasi.Enabled = true;
            }
        }

        void LoadPemilik()
        {
            var list = pemilikRepo.GetAll(null);
            cbPemilik.DataSource = list;
            cbPemilik.DisplayMember = "Nama";
            cbPemilik.ValueMember = "PemilikId";
        }

        void OnPemilikChanged()
        {
            if (cbPemilik.SelectedItem is not Pemilik p) return;

            _selectedPemilikId = p.PemilikId;
            txtNoWajib.Text = p.NomorWajibIuran ?? "";
            txtTempat.Text = p.TempatTinggal ?? "";

            // Reset pilihan
            _selectedTanahId = null;
            btnMutasi.Enabled = false;

            // Load Data Tanah (Menggunakan Repository yang sudah diperbaiki sebelumnya)
            gridSawah.DataSource = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "SAWAH");
            gridKering.DataSource = kepRepo.GetTanahAktifByPemilik(p.PemilikId, "TANAH_KERING");
        }

        // Method untuk membuka form mutasi (sebelumnya hilang)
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
                // Panggil proses mutasi di Repository
                kepRepo.Mutasi(
                    tanahId: _selectedTanahId.Value,
                    pemilikBaruId: f.PemilikBaruId,
                    tanggal: f.Tanggal,
                    sebab: f.Sebab,
                    fileBukti: f.FileBukti ?? ""
                );

                MessageBox.Show("Mutasi berhasil.");
                OnPemilikChanged(); // Refresh grid
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal: " + ex.Message);
            }
        }
    }
}