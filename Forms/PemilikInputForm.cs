using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class PemilikInputForm : Form
    {
        private readonly TextBox txtNama = new();
        private readonly TextBox txtNoC = new();
        private readonly TextBox txtAlamat = new();

        private readonly Label lblFile = new()
        {
            Text = "Belum ada scan Letter C...",
            AutoSize = true,
            ForeColor = Color.Gray
        };
        private readonly Button btnUpload = new()
        {
            Text = "📂 Upload Scan Letter C",
            AutoSize = true
        };

        private string? _uploadedFilePath = null;

        private readonly Button btnSave = new() { Text = "Simpan" };
        private readonly Button btnCancel = new() { Text = "Batal" };

        public Pemilik Result { get; private set; }

        public PemilikInputForm(Pemilik? existing = null)
        {
            Text = existing == null ? "Tambah Pemilik" : "Edit Pemilik";
            StartPosition = FormStartPosition.CenterParent;

            // DPI-safe
            AutoScaleMode = AutoScaleMode.Dpi;

            // Biar tombol nggak kepotong (lebih tinggi sedikit)
            MinimumSize = new Size(560, 480);
            Size = new Size(600, 520);

            Result = existing ?? new Pemilik();

            BuildUI();

            if (existing != null)
            {
                txtNama.Text = existing.Nama ?? "";
                txtNoC.Text = existing.NomorWajibIuran ?? "";
                txtAlamat.Text = existing.TempatTinggal ?? "";

                _uploadedFilePath = existing.FileBukti;
                if (!string.IsNullOrWhiteSpace(_uploadedFilePath))
                {
                    lblFile.Text = "File tersimpan: " + _uploadedFilePath;
                    lblFile.ForeColor = Color.Green;
                }
            }
        }

        private void BuildUI()
        {
            // ===== Container utama =====
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(16),
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 160));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // baris (tinggi fixed biar stabil di DPI)
            root.RowCount = 6;
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));   // Nama
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));   // Nomor
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));  // Tempat
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 90));   // Upload
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // spacer
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));   // tombol

            Label MakeLabel(string text) => new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            // ===== Field =====
            txtNama.Dock = DockStyle.Fill;

            txtAlamat.Dock = DockStyle.Fill;
            txtAlamat.Multiline = true;

            // ===== Row 0: Nama =====
            root.Controls.Add(MakeLabel("Nama Lengkap"), 0, 0);
            root.Controls.Add(txtNama, 1, 0);

            // ===== Row 1: Nomor (dibuat layout bener, jadi lebar normal) =====
            root.Controls.Add(MakeLabel("Nomor C / No Wajib"), 0, 1);

            var nomorLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(0),
            };
            nomorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220)); // lebar input
            nomorLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // sisa kosong

            txtNoC.Dock = DockStyle.Fill;
            nomorLayout.Controls.Add(txtNoC, 0, 0);

            root.Controls.Add(nomorLayout, 1, 1);

            // ===== Row 2: Tempat Tinggal =====
            root.Controls.Add(MakeLabel("Tempat Tinggal"), 0, 2);
            root.Controls.Add(txtAlamat, 1, 2);

            // ===== Row 3: Upload =====
            root.Controls.Add(MakeLabel("Scan Letter C"), 0, 3);

            var uploadPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = false
            };
            btnUpload.Click += (s, e) => UploadFile();
            uploadPanel.Controls.Add(btnUpload);
            uploadPanel.Controls.Add(lblFile);
            root.Controls.Add(uploadPanel, 1, 3);

            // ===== Row 5: Tombol (pakai table biar nggak kepotong) =====
            var btnLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                Padding = new Padding(0, 10, 0, 0),
            };
            btnLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // spacer kiri
            btnLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); // Batal
            btnLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110)); // Simpan

            btnCancel.Dock = DockStyle.Fill;
            btnSave.Dock = DockStyle.Fill;

            btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            btnSave.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtNama.Text))
                {
                    MessageBox.Show("Nama wajib diisi");
                    return;
                }

                Result.Nama = txtNama.Text.Trim();
                Result.NomorWajibIuran = string.IsNullOrWhiteSpace(txtNoC.Text) ? null : txtNoC.Text.Trim();
                Result.TempatTinggal = string.IsNullOrWhiteSpace(txtAlamat.Text) ? null : txtAlamat.Text.Trim();
                Result.FileBukti = _uploadedFilePath;

                DialogResult = DialogResult.OK;
                Close();
            };

            btnLayout.Controls.Add(btnCancel, 1, 0);
            btnLayout.Controls.Add(btnSave, 2, 0);

            // spacer row 4 (kosong)
            root.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 4);
            root.SetColumnSpan(root.GetControlFromPosition(0, 4), 2);

            // tombol row 5
            root.Controls.Add(btnLayout, 0, 5);
            root.SetColumnSpan(btnLayout, 2);

            Controls.Add(root);

            AcceptButton = btnSave;
            CancelButton = btnCancel;
        }

        private void UploadFile()
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Image/PDF Files|*.jpg;*.jpeg;*.png;*.pdf";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    Directory.CreateDirectory(Database.UploadDir);

                    string ext = Path.GetExtension(ofd.FileName);
                    string newName = "C-" + Guid.NewGuid().ToString("N")[..8] + ext;
                    string dest = Path.Combine(Database.UploadDir, newName);

                    File.Copy(ofd.FileName, dest, overwrite: true);

                    _uploadedFilePath = newName;

                    lblFile.Text = "File tersimpan: " + newName;
                    lblFile.ForeColor = Color.Green;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal upload: " + ex.Message);
                }
            }
        }
    }
}
