using System;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class PemilikInputForm : Form
    {
        private readonly PemilikRepository repo = new();
        private int? _pemilikId = null;

        // Input Controls
        TextBox txtNama = new();
        TextBox txtNomor = new();
        TextBox txtTempat = new();

        Button btnSimpan = new() { Text = "Simpan", DialogResult = DialogResult.OK, BackColor = System.Drawing.Color.FromArgb(0, 120, 212), ForeColor = System.Drawing.Color.White };
        Button btnBatal = new() { Text = "Batal", DialogResult = DialogResult.Cancel };

        // Constructor menerima objek Pemilik (jika edit) atau null (jika baru)
        public PemilikInputForm(Pemilik? p = null)
        {
            Text = p == null ? "Tambah Data Pemilik" : "Edit Data Pemilik";
            Size = new System.Drawing.Size(450, 280);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = System.Drawing.Color.White;

            BuildUI();

            if (p != null)
            {
                _pemilikId = p.PemilikId;
                txtNama.Text = p.Nama;
                txtNomor.Text = p.NomorWajibIuran;
                txtTempat.Text = p.TempatTinggal;
            }
        }

        void BuildUI()
        {
            int lblW = 120;
            int inputW = 280;
            int top = 20;
            int left = 20;

            Label L(string t, int y) => new() { Text = t, Left = left, Top = y, Width = lblW, Font = new System.Drawing.Font("Segoe UI", 10) };
            
            // Nama
            Controls.Add(L("Nama Lengkap", top));
            txtNama.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtNama);

            // No Wajib
            top += 40;
            Controls.Add(L("No Wajib Iuran", top));
            txtNomor.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtNomor);

            // Tempat Tinggal
            top += 40;
            Controls.Add(L("Tempat Tinggal", top));
            txtTempat.SetBounds(left + lblW, top - 3, inputW, 25);
            Controls.Add(txtTempat);

            // Tombol
            top += 60;
            var pnlBtn = new Panel { Dock = DockStyle.Bottom, Height = 60, BackColor = System.Drawing.Color.WhiteSmoke };
            
            btnSimpan.SetBounds(210, 15, 100, 32);
            btnBatal.SetBounds(320, 15, 90, 32);

            btnSimpan.Click += BtnSimpan_Click;
            
            pnlBtn.Controls.Add(btnSimpan);
            pnlBtn.Controls.Add(btnBatal);
            Controls.Add(pnlBtn);
        }

        void BtnSimpan_Click(object? sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtNama.Text))
                {
                    MessageBox.Show("Nama wajib diisi.");
                    return;
                }

                var p = new Pemilik
                {
                    Nama = txtNama.Text,
                    NomorWajibIuran = txtNomor.Text,
                    TempatTinggal = txtTempat.Text
                };

                if (_pemilikId == null)
                {
                    repo.Insert(p); // Insert Baru
                }
                else
                {
                    p.PemilikId = _pemilikId.Value;
                    repo.Update(p); // Update Data
                }

                Close(); // Tutup form, DialogResult otomatis OK
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
                // Jangan close form kalau error, biar user bisa benerin
                DialogResult = DialogResult.None; 
            }
        }
    }
}