using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class MutasiForm : Form
    {
        private readonly PemilikRepository pemilikRepo = new();
        
        ComboBox cbPemilikBaru = new();
        DateTimePicker dtTanggal = new();
        TextBox txtSebab = new();
        
        // Komponen Upload Baru
        Label lblFile = new() { Text = "Belum ada file dipilih...", AutoSize = true, ForeColor = Color.Gray };
        Button btnUpload = new() { Text = "📂 Upload Bukti C", Width = 120 };
        string? _uploadedFilePath = null;

        Button btnOk = new() { Text = "Proses Mutasi" };
        Button btnCancel = new() { Text = "Batal" };

        public int PemilikBaruId { get; private set; }
        public string Tanggal { get; private set; } = "";
        public string Sebab { get; private set; } = "";
        public string? FileBukti { get; private set; } = null; // Property baru

        private readonly int _pemilikLamaId;

        public MutasiForm(int pemilikLamaId)
        {
            _pemilikLamaId = pemilikLamaId;
            Text = "Mutasi / Pindah Tangan";
            Size = new Size(550, 400); // Diperbesar
            StartPosition = FormStartPosition.CenterParent;
            BuildUI();
            LoadPemilik();
        }

        void BuildUI()
        {
            int top = 20; int left = 20; int gap = 45; int lblW = 120; int inpW = 350;

            Label L(string t, int y) => new() { Text = t, Left = left, Top = y, Width = lblW };

            Controls.Add(L("Pemilik Baru", top));
            cbPemilikBaru.SetBounds(left + lblW, top - 3, inpW, 25);
            cbPemilikBaru.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(cbPemilikBaru);

            top += gap;
            Controls.Add(L("Tanggal Mutasi", top));
            dtTanggal.SetBounds(left + lblW, top - 3, 150, 25);
            dtTanggal.Format = DateTimePickerFormat.Custom;
            dtTanggal.CustomFormat = "yyyy-MM-dd";
            Controls.Add(dtTanggal);

            top += gap;
            Controls.Add(L("Sebab / Dasar", top));
            txtSebab.SetBounds(left + lblW, top - 3, inpW, 60); // Multiline
            txtSebab.Multiline = true;
            Controls.Add(txtSebab);

            // --- Bagian Upload Foto ---
            top += 80;
            Controls.Add(L("Foto Bukti C", top));
            btnUpload.SetBounds(left + lblW, top - 5, 130, 30);
            btnUpload.Click += BtnUpload_Click;
            Controls.Add(btnUpload);

            lblFile.SetBounds(left + lblW + 140, top, 200, 25);
            Controls.Add(lblFile);

            // Tombol Aksi
            top += 60;
            btnOk.SetBounds(left + lblW, top, 120, 35);
            btnCancel.SetBounds(left + lblW + 130, top, 100, 35);

            btnOk.Click += BtnOk_Click;
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            Controls.AddRange(new Control[] { btnOk, btnCancel });
        }

        void BtnUpload_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.pdf";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                // Copy file ke folder AppData
                try
                {
                    string ext = Path.GetExtension(ofd.FileName);
                    string newName = Guid.NewGuid().ToString() + ext;
                    string destPath = Path.Combine(Database.UploadDir, newName); // Simpan di folder khusus
                    
                    File.Copy(ofd.FileName, destPath);
                    _uploadedFilePath = newName; // Simpan nama filenya saja di DB

                    lblFile.Text = "File siap: " + Path.GetFileName(ofd.FileName);
                    lblFile.ForeColor = Color.Green;
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal upload: " + ex.Message);
                }
            }
        }

        void LoadPemilik()
        {
            var list = new PemilikRepository().GetAll(null).Where(p => p.PemilikId != _pemilikLamaId).ToList();
            cbPemilikBaru.DataSource = list;
            cbPemilikBaru.DisplayMember = "Nama";
            cbPemilikBaru.ValueMember = "PemilikId";
        }

        void BtnOk_Click(object? sender, EventArgs e)
        {
            if (cbPemilikBaru.SelectedItem is not Pemilik p) { MessageBox.Show("Pilih pemilik baru."); return; }
            if (string.IsNullOrWhiteSpace(txtSebab.Text)) { MessageBox.Show("Isi sebab mutasi."); return; }

            PemilikBaruId = p.PemilikId;
            Tanggal = dtTanggal.Value.ToString("yyyy-MM-dd");
            Sebab = txtSebab.Text;
            FileBukti = _uploadedFilePath; // Kirim path file

            DialogResult = DialogResult.OK;
            Close();
        }
    }
}