using System;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class PemilikForm : Form
    {
        Panel panelGrid = new();
        TextBox txtNama = new();
        TextBox txtNomor = new();
        TextBox txtTempat = new();
        TextBox txtCari = new();
        Button btnSimpan = new();
        DataGridView grid = new();

        PemilikRepository repo = new();

        Button btnUpdate = new() { Text = "Update" };
        Button btnHapus = new() { Text = "Hapus" };

        private int? _selectedPemilikId = null;

        public PemilikForm()
        {
            Text = "Data Pemilik";
            Width = 900;
            Height = 600;
            MinimumSize = new System.Drawing.Size(900, 600);
            StartPosition = FormStartPosition.CenterScreen;

            // bikin layout responsif tanpa scroll (lebih enak)
            AutoScroll = false;

            // ----- Label & Input -----
            Label lblNama = new() { Text = "Nama", Top = 15, Left = 10 };
            txtNama.SetBounds(120, 10, 350, 25);
            txtNama.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label lblNomor = new() { Text = "No Wajib Iuran", Top = 45, Left = 10 };
            txtNomor.SetBounds(120, 40, 350, 25);
            txtNomor.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label lblTempat = new() { Text = "Tempat Tinggal", Top = 75, Left = 10 };
            txtTempat.SetBounds(120, 70, 350, 25);
            txtTempat.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            // ----- Buttons -----
            btnSimpan.Text = "Simpan";
            btnSimpan.SetBounds(120, 110, 100, 30);
            btnSimpan.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnSimpan.Click += BtnSimpan_Click;

            btnUpdate.SetBounds(230, 110, 100, 30);
            btnUpdate.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnUpdate.Click += BtnUpdate_Click;

            btnHapus.SetBounds(340, 110, 100, 30);
            btnHapus.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btnHapus.Click += BtnHapus_Click;

            // ----- Search -----
            Label lblCari = new() { Text = "Cari", Top = 160, Left = 10 };
            txtCari.SetBounds(120, 155, 350, 25);
            txtCari.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtCari.TextChanged += (s, e) => LoadData(txtCari.Text);

            // ----- Grid Panel (ngisi sisa layar) -----
            panelGrid.Left = 10;
            panelGrid.Top = 190;
            panelGrid.Width = ClientSize.Width - 20;
            panelGrid.Height = ClientSize.Height - panelGrid.Top - 10;
            panelGrid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            // grid di-dock fill dalam panel
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AutoGenerateColumns = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.RowHeadersVisible = false;
            grid.CellClick += Grid_CellClick;

            panelGrid.Controls.Add(grid);

            Controls.AddRange(new Control[]
            {
                lblNama, txtNama,
                lblNomor, txtNomor,
                lblTempat, txtTempat,
                btnSimpan, btnUpdate, btnHapus,
                lblCari, txtCari,
                panelGrid
            });

            LoadData();
        }

        void LoadData(string? keyword = null)
        {
            grid.DataSource = repo.GetAll(
                string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim()
            );

            // rapihin kolom (setelah DataSource terpasang)
            if (grid.Columns["PemilikId"] != null) grid.Columns["PemilikId"].HeaderText = "ID";
            if (grid.Columns["Nama"] != null) grid.Columns["Nama"].HeaderText = "Nama";
            if (grid.Columns["NomorWajibIuran"] != null) grid.Columns["NomorWajibIuran"].HeaderText = "No Wajib Iuran";
            if (grid.Columns["TempatTinggal"] != null) grid.Columns["TempatTinggal"].HeaderText = "Tempat Tinggal";

            // hide kolom yang belum dipakai
            HideColumn("AlamatDetail");
            HideColumn("DusunId");
            HideColumn("Rt");
            HideColumn("Rw");
            HideColumn("Nik");
            HideColumn("NoHp");

            // auto size biar rapi
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // ID jangan terlalu lebar
            if (grid.Columns["PemilikId"] != null)
                grid.Columns["PemilikId"].FillWeight = 15;
        }

        void HideColumn(string name)
        {
            if (grid.Columns[name] != null)
                grid.Columns[name].Visible = false;
        }

        void BtnSimpan_Click(object? sender, EventArgs e)
        {
            try
            {
                repo.Insert(new Pemilik
                {
                    Nama = txtNama.Text,
                    NomorWajibIuran = txtNomor.Text,
                    TempatTinggal = txtTempat.Text
                });

                ClearInput();
                LoadData(txtCari.Text);
                MessageBox.Show("Berhasil menyimpan data pemilik.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        void BtnUpdate_Click(object? sender, EventArgs e)
        {
            try
            {
                if (_selectedPemilikId == null)
                {
                    MessageBox.Show("Pilih data yang akan diupdate.");
                    return;
                }

                repo.Update(new Pemilik
                {
                    PemilikId = _selectedPemilikId.Value,
                    Nama = txtNama.Text,
                    NomorWajibIuran = txtNomor.Text,
                    TempatTinggal = txtTempat.Text
                });

                ClearInput();
                LoadData(txtCari.Text);
                MessageBox.Show("Berhasil update data pemilik.");
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }


        void BtnHapus_Click(object? sender, EventArgs e)
        {
            if (_selectedPemilikId == null)
            {
                MessageBox.Show("Pilih data yang akan dihapus.");
                return;
            }

            var confirm = MessageBox.Show("Yakin ingin menghapus data ini?", "Konfirmasi Hapus", MessageBoxButtons.YesNo);
            if (confirm == DialogResult.Yes)
            {
                repo.Delete(_selectedPemilikId.Value);
                _selectedPemilikId = null;
                txtNama.Clear();
                txtNomor.Clear();
                txtTempat.Clear();
                LoadData();
            }
        }

        void ClearInput()
        {
            txtNama.Clear();
            txtNomor.Clear();
            txtTempat.Clear();
            _selectedPemilikId = null;
        }
        void Grid_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; // header

            var row = grid.Rows[e.RowIndex];
            _selectedPemilikId = (int)row.Cells["PemilikId"].Value;
            txtNama.Text = row.Cells["Nama"].Value?.ToString() ?? "";
            txtNomor.Text = row.Cells["NomorWajibIuran"].Value?.ToString() ?? "";
            txtTempat.Text = row.Cells["TempatTinggal"].Value?.ToString() ?? "";
        }
    }

}
