using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class TanahInputForm : Form
    {
        private readonly TanahRepository repo = new();
        private readonly KepemilikanRepository kepRepo = new();
        private readonly PemilikRepository pemilikRepo = new();

        private int? _tanahId = null;

        ComboBox cbPemilikAwal = new();
        ComboBox cbJenis = new();
        TextBox txtPersil = new();
        TextBox txtHuruf = new();
        TextBox txtKelas = new();
        TextBox txtLokasi = new();
        CheckBox chkAktif = new();
        
        // Tambahan Upload
        Button btnUpload = new() { Text = "📷 Upload Bukti Awal" };
        Label lblFile = new() { Text = "", AutoSize = true, ForeColor = Color.Blue };
        string? _uploadedFile = null;

        NumericUpDown nLHa = new(), nLDa = new(), nLR = new(), nLS = new();
        NumericUpDown nIHa = new(), nIDa = new(), nIR = new(), nIS = new();

        Button btnSimpan = new() { Text = "Simpan", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
        Button btnBatal = new() { Text = "Batal", DialogResult = DialogResult.Cancel };

        public TanahInputForm(Tanah? t = null)
        {
            Text = t == null ? "Tambah Data Tanah" : "Edit Data Tanah";
            Size = new Size(550, 650);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            BuildUI();
            LoadPemilik();

            if (t != null)
            {
                _tanahId = t.TanahId;
                cbJenis.Text = t.JenisTanah;
                txtPersil.Text = t.NoPersil;
                txtHuruf.Text = t.HurufBagianPersil;
                txtKelas.Text = t.KelasTanah;
                txtLokasi.Text = t.LokasiKeterangan;
                chkAktif.Checked = t.Aktif == 1;
                nLHa.Value = t.LuasHa; nLDa.Value = t.LuasDa; nLR.Value = t.LuasR; nLS.Value = t.LuasS;
                nIHa.Value = t.IuranHa; nIDa.Value = t.IuranDa; nIR.Value = t.IuranR; nIS.Value = t.IuranS;
                
                // Disable input pemilik & file awal saat edit (karena ini cuma edit fisik tanah)
                cbPemilikAwal.Enabled = false;
                btnUpload.Enabled = false; 
            }
        }

        void BuildUI()
        {
            int lblW = 140; int inputW = 300; int left = 20; int top = 20; int gap = 35;
            Label L(string text, int y) => new() { Text = text, Left = left, Top = y, Width = lblW };

            Controls.Add(L("Pemilik Awal", top));
            cbPemilikAwal.SetBounds(left + lblW, top - 3, inputW, 25);
            cbPemilikAwal.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(cbPemilikAwal);

            // TOMBOL UPLOAD DI BAWAH PEMILIK AWAL
            top += gap;
            btnUpload.SetBounds(left + lblW, top - 5, 160, 28);
            btnUpload.Click += BtnUpload_Click;
            Controls.Add(L("Bukti Kepemilikan", top));
            Controls.Add(btnUpload);
            
            lblFile.SetBounds(left + lblW + 170, top, 150, 25);
            Controls.Add(lblFile);

            top += gap + 10; // Spacer

            Controls.Add(L("Jenis Tanah", top));
            cbJenis.Items.AddRange(new object[] { "SAWAH", "TANAH_KERING" });
            cbJenis.SelectedIndex = 0;
            cbJenis.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(cbJenis);

            top += gap;
            Controls.Add(L("No Persil", top));
            txtPersil.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtPersil);

            top += gap;
            Controls.Add(L("Huruf Bagian", top));
            txtHuruf.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtHuruf);

            top += gap;
            Controls.Add(L("Kelas Tanah", top));
            txtKelas.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtKelas);

            // Group Luas
            top += gap;
            var gbLuas = new GroupBox { Text = "Luas (Ha / da / r / s)", Left = left, Top = top, Width = 440, Height = 60 };
            void SetupNum(NumericUpDown n) { n.Minimum = 0; n.Maximum = 1000000; n.Width = 80; }
            SetupNum(nLHa); SetupNum(nLDa); SetupNum(nLR); SetupNum(nLS);
            nLHa.Left = 10; nLHa.Top = 25; nLDa.Left = 100; nLDa.Top = 25; nLR.Left = 190; nLR.Top = 25; nLS.Left = 280; nLS.Top = 25;
            gbLuas.Controls.AddRange(new Control[] { nLHa, nLDa, nLR, nLS });
            Controls.Add(gbLuas);

            // Group Iuran
            top += 70;
            var gbIuran = new GroupBox { Text = "Iuran (Rp)", Left = left, Top = top, Width = 440, Height = 60 };
            SetupNum(nIHa); SetupNum(nIDa); SetupNum(nIR); SetupNum(nIS);
            nIHa.Left = 10; nIHa.Top = 25; nIDa.Left = 100; nIDa.Top = 25; nIR.Left = 190; nIR.Top = 25; nIS.Left = 280; nIS.Top = 25;
            gbIuran.Controls.AddRange(new Control[] { nIHa, nIDa, nIR, nIS });
            Controls.Add(gbIuran);

            top += 70;
            Controls.Add(L("Lokasi / Ket", top));
            txtLokasi.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtLokasi);

            top += gap;
            chkAktif.Text = "Status Aktif"; chkAktif.Checked = true;
            chkAktif.SetBounds(left + lblW, top, 200, 25);
            Controls.Add(chkAktif);

            var pnlBtn = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = Color.WhiteSmoke };
            btnSimpan.SetBounds(260, 15, 100, 32);
            btnBatal.SetBounds(370, 15, 90, 32);
            btnSimpan.Click += BtnSimpan_Click;
            pnlBtn.Controls.Add(btnSimpan); pnlBtn.Controls.Add(btnBatal);
            Controls.Add(pnlBtn);
        }

        void BtnUpload_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.pdf";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try {
                    string ext = Path.GetExtension(ofd.FileName);
                    string newName = Guid.NewGuid().ToString() + ext;
                    string destPath = Path.Combine(Database.UploadDir, newName);
                    File.Copy(ofd.FileName, destPath);
                    _uploadedFile = newName;
                    lblFile.Text = "File Terupload";
                } catch (Exception ex) { MessageBox.Show("Gagal upload: " + ex.Message); }
            }
        }

        void LoadPemilik()
        {
            cbPemilikAwal.DataSource = pemilikRepo.GetAll(null);
            cbPemilikAwal.DisplayMember = "Nama";
            cbPemilikAwal.ValueMember = "PemilikId";
            cbPemilikAwal.SelectedIndex = -1;
        }

        void BtnSimpan_Click(object? sender, EventArgs e)
        {
            try
            {
                var t = new Tanah
                {
                    JenisTanah = cbJenis.Text, NoPersil = txtPersil.Text, HurufBagianPersil = txtHuruf.Text, KelasTanah = txtKelas.Text,
                    LuasHa = (int)nLHa.Value, LuasDa = (int)nLDa.Value, LuasR = (int)nLR.Value, LuasS = (int)nLS.Value,
                    IuranHa = (int)nIHa.Value, IuranDa = (int)nIDa.Value, IuranR = (int)nIR.Value, IuranS = (int)nIS.Value,
                    LokasiKeterangan = txtLokasi.Text, Aktif = chkAktif.Checked ? 1 : 0
                };

                if (_tanahId == null)
                {
                    if (cbPemilikAwal.SelectedItem is not Pemilik p) { MessageBox.Show("Pilih Pemilik Awal!"); return; }
                    
                    int newId = repo.Insert(t);
                    // PANGGIL SET PEMILIK DENGAN FILE BUKTI
                    kepRepo.SetPemilikAwal(newId, p.PemilikId, DateTime.Now.ToString("yyyy-MM-dd"), "Pendaftaran Awal", _uploadedFile ?? "");
                }
                else
                {
                    t.TanahId = _tanahId.Value;
                    repo.Update(t);
                }
                Close();
            }
            catch (Exception ex) { MessageBox.Show("Error: " + ex.Message); DialogResult = DialogResult.None; }
        }
    }
}