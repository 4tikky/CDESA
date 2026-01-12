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
        private int? _pemilikLockedId = null; // kalau tambah dari BukuC -> pemilik dikunci

        ComboBox cbPemilikAwal = new();
        ComboBox cbJenis = new();
        TextBox txtPersil = new();
        TextBox txtKelas = new();
        TextBox txtSebab = new();
        CheckBox chkAktif = new();

        // Upload
        Label lblFile = new() { Text = "", AutoSize = true, ForeColor = Color.Blue };
        string? _uploadedFile = null;

        NumericUpDown nLHa = new(), nLDa = new();
        NumericUpDown nIR = new(), nIS = new();

        Button btnSimpan = new() { Text = "Simpan", DialogResult = DialogResult.OK, BackColor = Color.FromArgb(0, 120, 212), ForeColor = Color.White };
        Button btnBatal = new() { Text = "Batal", DialogResult = DialogResult.Cancel };

        // Mode normal:
        // - t == null => tambah tanah (pemilik dipilih manual)
        // - t != null => edit tanah (pemilik & bukti awal tidak bisa diubah)
        public TanahInputForm(Tanah? t = null)
        {
            Text = t == null ? "Tambah Data Tanah" : "Edit Data Tanah";
            Size = new Size(550, 680);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.White;

            BuildUI();
            LoadPemilik(); // isi combobox

            if (t != null)
            {
                _tanahId = t.TanahId;

                cbJenis.Text = t.JenisTanah;
                txtPersil.Text = t.NoPersil;
                txtKelas.Text = t.KelasDesa;
                txtSebab.Text = t.LokasiKeterangan;
                chkAktif.Checked = t.Aktif == 1;

                nLHa.Value = t.LuasHa; nLDa.Value = t.LuasDa;
                nIR.Value = t.IuranR; nIS.Value = t.IuranS;

                cbPemilikAwal.Enabled = false;
            }
        }

        // Mode tambah dari BukuC: pemilik sudah ditentukan
        public TanahInputForm(int pemilikId) : this((Tanah?)null)
        {
            _pemilikLockedId = pemilikId;

            // setelah LoadPemilik() di ctor utama, sekarang set & lock
            cbPemilikAwal.SelectedValue = pemilikId;
            cbPemilikAwal.Enabled = false;
        }

        void BuildUI()
        {
            int lblW = 140; int inputW = 300; int left = 20; int top = 20; int gap = 35;
            Label L(string text, int y, int h = 25) => new()
            {
                Text = text, 
                Left = left, 
                Top = y, 
                Width = lblW,
                Height = h,
                AutoSize = false,
            };

            Controls.Add(L("Pemilik Awal", top));
            cbPemilikAwal.SetBounds(left + lblW, top - 3, inputW, 25);
            cbPemilikAwal.DropDownStyle = ComboBoxStyle.DropDownList;
            Controls.Add(cbPemilikAwal);

            lblFile.SetBounds(left + lblW + 170, top, 200, 25);
            Controls.Add(lblFile);

            top += gap + 10;

            Controls.Add(L("Jenis Tanah", top));
            cbJenis.Items.AddRange(new object[] { "SAWAH", "TANAH_KERING" });
            cbJenis.SelectedIndex = 0;
            cbJenis.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(cbJenis);

            top += gap;
            Controls.Add(L("No Persil &\nHuruf bagian persil", top));
            txtPersil.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtPersil);

            top += gap;
            Controls.Add(L("Kelas Desa", top));
            txtKelas.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtKelas);

            // Group Luas
            top += gap;
            var gbLuas = new GroupBox { Text = "Luas (Ha / da)", Left = left, Top = top, Width = 440, Height = 60 };
            void SetupNum(NumericUpDown n) { n.Minimum = 0; n.Maximum = 1000000; n.Width = 80; }
            SetupNum(nLHa); SetupNum(nLDa);
            nLHa.Left = 10; nLHa.Top = 25; nLDa.Left = 100; nLDa.Top = 25;
            gbLuas.Controls.AddRange(new Control[] { nLHa, nLDa });
            Controls.Add(gbLuas);

            // Group Iuran
            top += 70;
            var gbIuran = new GroupBox { Text = "Iuran", Left = left, Top = top, Width = 440, Height = 60 };
            SetupNum(nIR); SetupNum(nIS);
            nIR.Left = 10; nIR.Top = 25; nIS.Left = 100; nIS.Top = 25;
            gbIuran.Controls.AddRange(new Control[] { nIR, nIS });
            Controls.Add(gbIuran);

            top += 70;
            Controls.Add(L("Sebab dan\nTgl Perubahan", top, 50));
            txtSebab.Multiline = true;
            txtSebab.ScrollBars = ScrollBars.Vertical;
            txtSebab.SetBounds(left + lblW, top - 3, inputW, 60);
            Controls.Add(txtSebab);

            top += 65;
            chkAktif.Text = "Status Aktif";
            chkAktif.Checked = true;
            chkAktif.SetBounds(left + lblW, top, 200, 25);
            Controls.Add(chkAktif);

            var pnlBtn = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = Color.WhiteSmoke };
            btnSimpan.SetBounds(260, 15, 100, 32);
            btnBatal.SetBounds(370, 15, 90, 32);
            btnSimpan.Click += BtnSimpan_Click;
            pnlBtn.Controls.Add(btnSimpan);
            pnlBtn.Controls.Add(btnBatal);
            Controls.Add(pnlBtn);
        }

        void BtnUpload_Click(object? sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "Image/PDF|*.jpg;*.jpeg;*.png;*.pdf";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    string ext = Path.GetExtension(ofd.FileName);
                    string newName = Guid.NewGuid().ToString() + ext;
                    string destPath = Path.Combine(Database.UploadDir, newName);
                    File.Copy(ofd.FileName, destPath, overwrite: true);

                    _uploadedFile = newName;
                    lblFile.Text = "File Terupload";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Gagal upload: " + ex.Message);
                }
            }
        }

        void LoadPemilik()
        {
            cbPemilikAwal.DataSource = pemilikRepo.GetAll();
            cbPemilikAwal.DisplayMember = "Nama";
            cbPemilikAwal.ValueMember = "PemilikId";

            // default kosong untuk mode tambah normal
            cbPemilikAwal.SelectedIndex = -1;

            // kalau dari BukuC (pemilik terkunci), pastikan ter-set
            if (_pemilikLockedId != null)
            {
                cbPemilikAwal.SelectedValue = _pemilikLockedId.Value;
                cbPemilikAwal.Enabled = false;
            }
        }

        void BtnSimpan_Click(object? sender, EventArgs e)
        {
            try
            {
                var t = new Tanah
                {
                    JenisTanah = cbJenis.Text,
                    NoPersil = txtPersil.Text,
                    KelasDesa = txtKelas.Text,

                    LuasHa = (int)nLHa.Value,
                    LuasDa = (int)nLDa.Value,

                    IuranR = (int)nIR.Value,
                    IuranS = (int)nIS.Value,

                    LokasiKeterangan = txtSebab.Text,
                    Aktif = chkAktif.Checked ? 1 : 0
                };

                if (_tanahId == null)
                {
                    if (cbPemilikAwal.SelectedItem is not Pemilik p)
                    {
                        MessageBox.Show("Pilih Pemilik Awal!");
                        DialogResult = DialogResult.None;
                        return;
                    }

                    int newId = repo.Insert(t);

                    // set pemilik awal + bukti
                    kepRepo.SetPemilikAwal(
                        tanahId: newId,
                        pemilikId: p.PemilikId,
                        tanggalMulai: DateTime.Now.ToString("yyyy-MM-dd"),
                        keterangan: "Pendaftaran Awal",
                        fileBukti: _uploadedFile ?? ""
                    );
                }
                else
                {
                    t.TanahId = _tanahId.Value;
                    repo.Update(t);
                }

                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
                DialogResult = DialogResult.None;
            }
        }
    }
}
