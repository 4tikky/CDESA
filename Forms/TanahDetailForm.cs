using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class TanahDetailForm : Form
    {
        private readonly KepemilikanRepository kepRepo = new();
        private readonly Tanah _tanah;

        private Label lblNoPersil = new();
        private Label lblKelas = new();
        private Label lblLuas = new();
        private Label lblLokasi = new();

        private DataGridView gridRiwayat = new();

        public TanahDetailForm(Tanah tanah)
        {
            _tanah = tanah;

            Text = $"Rincian Persil: {tanah.NoPersil}";
            Size = new Size(860, 560);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            BuildUI();
            LoadHeader();
            LoadRiwayat();
        }

        void BuildUI()
        {
            // ===== Root =====
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(16),
                BackColor = Color.White
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));  // header info
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));   // title
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // grid
            Controls.Add(root);

            // ===== Info Panel =====
            var info = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 3,
                BackColor = Color.White
            };
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
            info.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            Label L(string t) => new() { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            lblNoPersil = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            lblKelas = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            lblLuas = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            lblLokasi = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };

            info.Controls.Add(L("No. Persil & Huruf bagian Persil"), 0, 0);
            info.Controls.Add(lblNoPersil, 1, 0);

            info.Controls.Add(L("Kelas Desa"), 0, 1);
            info.Controls.Add(lblKelas, 1, 1);
            info.Controls.Add(L("Luas Total"), 2, 1);
            info.Controls.Add(lblLuas, 3, 1);

            info.Controls.Add(L("Lokasi"), 0, 2);
            info.Controls.Add(lblLokasi, 1, 2);
            info.SetColumnSpan(lblLokasi, 3);

            root.Controls.Add(info, 0, 0);

            // ===== Title =====
            var title = new Label
            {
                Text = "Riwayat Kepemilikan (Mutasi)",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 120, 212),
                TextAlign = ContentAlignment.MiddleLeft
            };
            root.Controls.Add(title, 0, 1);

            // ===== Grid Riwayat =====
            gridRiwayat.Dock = DockStyle.Fill;
            gridRiwayat.BackgroundColor = Color.White;
            gridRiwayat.BorderStyle = BorderStyle.None;

            gridRiwayat.ReadOnly = true;
            gridRiwayat.AllowUserToAddRows = false;
            gridRiwayat.AllowUserToDeleteRows = false;
            gridRiwayat.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            gridRiwayat.MultiSelect = false;
            gridRiwayat.RowHeadersVisible = false;
            gridRiwayat.AutoGenerateColumns = false;
            gridRiwayat.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            gridRiwayat.EnableHeadersVisualStyles = false;
            gridRiwayat.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(235, 235, 235);
            gridRiwayat.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            gridRiwayat.ColumnHeadersHeight = 38;

            gridRiwayat.Columns.Clear();
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "No", DataPropertyName = "No", FillWeight = 8 });
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Nama Pemilik", DataPropertyName = "NamaPemilik", FillWeight = 25 });
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tanggal Mulai", DataPropertyName = "Periode", FillWeight = 18 });
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Keterangan", DataPropertyName = "Keterangan", FillWeight = 30 });
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Status", DataPropertyName = "Status", FillWeight = 10 });
            gridRiwayat.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Bukti", DataPropertyName = "BuktiTeks", FillWeight = 12 });

            // double click "Bukti" -> buka file jika ada
            gridRiwayat.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (gridRiwayat.Rows[e.RowIndex].DataBoundItem is RiwayatRow rr)
                {
                    if (string.IsNullOrEmpty(rr.FileBukti))
                    {
                        MessageBox.Show("Tidak ada file bukti untuk baris ini.");
                        return;
                    }

                    try
                    {
                        string path = Path.Combine(Database.UploadDir, rr.FileBukti);
                        if (!File.Exists(path))
                        {
                            MessageBox.Show("File bukti tidak ditemukan di folder upload:\n" + path);
                            return;
                        }

                        Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Gagal membuka file: " + ex.Message);
                    }
                }
            };

            root.Controls.Add(gridRiwayat, 0, 2);
        }

        void LoadHeader()
        {
            lblNoPersil.Text = $": {_tanah.NoPersil}";
            lblKelas.Text = $": {_tanah.KelasDesa}";

            // format luas
            lblLuas.Text = $": {_tanah.LuasHa} Ha, {_tanah.LuasDa} da";
            lblLokasi.Text = $": {_tanah.LokasiKeterangan}";
        }

        void LoadRiwayat()
        {
            // ✅ Ini kuncinya: ambil dari kepemilikan_tanah
            var list = kepRepo.GetRiwayatByTanah(_tanah.TanahId);

            gridRiwayat.DataSource = list;
            gridRiwayat.ClearSelection();
            gridRiwayat.CurrentCell = null;
        }
    }
}
