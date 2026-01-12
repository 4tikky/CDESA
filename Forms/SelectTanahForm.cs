using System;
using System.Drawing;
using System.Windows.Forms;
using CDesaDesktop.Data;
using CDesaDesktop.Models;

namespace CDesaDesktop.Forms
{
    public class SelectTanahForm : Form
    {
        private readonly TanahRepository repo = new();

        private readonly DataGridView grid = new();
        private readonly TextBox txtNoPersil = new();
        private readonly TextBox txtLokasi = new();
        private readonly ComboBox cbJenis = new();

        private readonly Button btnPilih = new() { Text = "Pilih", Enabled = false };
        private readonly Button btnBatal = new() { Text = "Batal" };

        public int? SelectedTanahId { get; private set; }

        public SelectTanahForm()
        {
            Text = "Pilih Tanah";
            Width = 900;
            Height = 500;
            StartPosition = FormStartPosition.CenterParent;

            BuildUI();
            LoadData();
        }

        void BuildUI()
        {
            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 55, Padding = new Padding(10), BackColor = Color.WhiteSmoke };

            pnlTop.Controls.Add(new Label { Text = "No Persil:", Left = 10, Top = 18, AutoSize = true });
            txtNoPersil.SetBounds(70, 14, 160, 25);
            pnlTop.Controls.Add(txtNoPersil);

            pnlTop.Controls.Add(new Label { Text = "Lokasi:", Left = 250, Top = 18, AutoSize = true });
            txtLokasi.SetBounds(300, 14, 180, 25);
            pnlTop.Controls.Add(txtLokasi);

            pnlTop.Controls.Add(new Label { Text = "Jenis:", Left = 500, Top = 18, AutoSize = true });
            cbJenis.SetBounds(540, 14, 140, 25);
            cbJenis.DropDownStyle = ComboBoxStyle.DropDownList;
            cbJenis.Items.AddRange(new object[] { "", "SAWAH", "TANAH_KERING" });
            cbJenis.SelectedIndex = 0;
            pnlTop.Controls.Add(cbJenis);

            var btnCari = new Button { Text = "Cari", Left = 700, Top = 13, Width = 70, Height = 28 };
            btnCari.Click += (s, e) => LoadData();
            pnlTop.Controls.Add(btnCari);

            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(10), BackColor = Color.WhiteSmoke };
            btnPilih.SetBounds(Width - 220, 12, 90, 32);
            btnBatal.SetBounds(Width - 120, 12, 90, 32);
            btnPilih.Anchor = AnchorStyles.Right | AnchorStyles.Top;
            btnBatal.Anchor = AnchorStyles.Right | AnchorStyles.Top;

            btnPilih.Click += (s, e) =>
            {
                if (SelectedTanahId == null) return;
                DialogResult = DialogResult.OK;
                Close();
            };
            btnBatal.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };

            pnlBottom.Controls.Add(btnPilih);
            pnlBottom.Controls.Add(btnBatal);

            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoGenerateColumns = true;

            grid.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = grid.Rows[e.RowIndex].DataBoundItem as Tanah;
                SelectedTanahId = row?.TanahId;
                btnPilih.Enabled = SelectedTanahId != null;
            };

            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var row = grid.Rows[e.RowIndex].DataBoundItem as Tanah;
                SelectedTanahId = row?.TanahId;
                if (SelectedTanahId != null)
                {
                    DialogResult = DialogResult.OK;
                    Close();
                }
            };

            Controls.Add(grid);
            Controls.Add(pnlTop);
            Controls.Add(pnlBottom);
        }

        void LoadData()
        {
            string? noPersil = string.IsNullOrWhiteSpace(txtNoPersil.Text) ? null : txtNoPersil.Text.Trim();
            string? lokasi = string.IsNullOrWhiteSpace(txtLokasi.Text) ? null : txtLokasi.Text.Trim();
            string? jenis = string.IsNullOrWhiteSpace(cbJenis.Text) ? null : cbJenis.Text.Trim();

            grid.DataSource = repo.GetAll(noPersil, lokasi, jenis, null, 1);

            // rapihin kolom
            Hide("IuranHa"); Hide("IuranDa"); Hide("IuranR"); Hide("IuranS");
            Hide("CreatedAt"); Hide("UpdatedAt"); Hide("Aktif");

            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            btnPilih.Enabled = false;
            SelectedTanahId = null;
        }

        void Hide(string col)
        {
            if (grid.Columns[col] != null) grid.Columns[col].Visible = false;
        }
    }
}
