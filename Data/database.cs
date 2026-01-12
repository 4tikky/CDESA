using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace CDesaDesktop.Data
{
    public static class Database
    {
        private static readonly string AppDir = 
            AppContext.BaseDirectory;
        public static readonly string DataDir =
            Path.Combine(AppDir, "data");
        public static readonly string UploadDir = Path.Combine(AppDir, "uploads");
        private static readonly string DbPath = Path.Combine(DataDir, "cdesa.db");

        public static string ConnectionString => $"Data Source={DbPath}";

        public static void Initialize()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(UploadDir);

            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();

            // Enable FK
            using (var pragma = conn.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = ON;";
                pragma.ExecuteNonQuery();
            }

            CreateTables(conn);
            MigrateDatabase(conn);
        }

        private static void CreateTables(SqliteConnection conn)
        {
            var sql = @"
CREATE TABLE IF NOT EXISTS dusun (
  dusun_id     INTEGER PRIMARY KEY AUTOINCREMENT,
  nama_dusun   TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS pemilik (
  pemilik_id          INTEGER PRIMARY KEY AUTOINCREMENT,
  nama                TEXT NOT NULL,
  nomor_wajib_iuran   TEXT,
  tempat_tinggal      TEXT,
  alamat_detail       TEXT,
  dusun_id            INTEGER,
  rt                  TEXT,
  rw                  TEXT,
  nik                 TEXT,
  no_hp               TEXT,
  -- file_identitas ditambahkan via migrasi agar aman untuk DB lama
  created_at          TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at          TEXT NOT NULL DEFAULT (datetime('now')),
  FOREIGN KEY (dusun_id) REFERENCES dusun(dusun_id)
);

CREATE INDEX IF NOT EXISTS idx_pemilik_nama ON pemilik(nama);
CREATE INDEX IF NOT EXISTS idx_pemilik_nomor ON pemilik(nomor_wajib_iuran);

CREATE TABLE IF NOT EXISTS tanah (
  tanah_id              INTEGER PRIMARY KEY AUTOINCREMENT,
  jenis_tanah           TEXT NOT NULL CHECK (jenis_tanah IN ('SAWAH','TANAH_KERING')),
  no_persil             TEXT NOT NULL,
  kelas_desa            TEXT,
  luas_ha               INTEGER NOT NULL DEFAULT 0,
  luas_da               INTEGER NOT NULL DEFAULT 0,
  iuran_r               INTEGER NOT NULL DEFAULT 0,
  iuran_s               INTEGER NOT NULL DEFAULT 0,
  lokasi_keterangan     TEXT,
  aktif                 INTEGER NOT NULL DEFAULT 1 CHECK (aktif IN (0,1)),
  created_at            TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at            TEXT NOT NULL DEFAULT (datetime('now')),
  UNIQUE (jenis_tanah, no_persil)
);

CREATE TABLE IF NOT EXISTS kepemilikan_tanah (
    kepemilikan_id INTEGER PRIMARY KEY AUTOINCREMENT,
    tanah_id INTEGER NOT NULL,
    pemilik_id INTEGER NOT NULL,
    tanggal_mulai TEXT NOT NULL,
    tanggal_selesai TEXT NULL,
    keterangan TEXT NULL,
    -- file_bukti ditambahkan via migrasi
    aktif INTEGER NOT NULL DEFAULT 1,
    created_at TEXT NOT NULL DEFAULT (datetime('now')),
    updated_at TEXT NOT NULL DEFAULT (datetime('now')),
    FOREIGN KEY (tanah_id) REFERENCES tanah(tanah_id),
    FOREIGN KEY (pemilik_id) REFERENCES pemilik(pemilik_id)
);

CREATE TABLE IF NOT EXISTS mutasi_tanah (
  mutasi_id         INTEGER PRIMARY KEY AUTOINCREMENT,
  tanah_id          INTEGER NOT NULL,
  dari_pemilik_id   INTEGER,
  ke_pemilik_id     INTEGER,
  tgl_perubahan     TEXT NOT NULL,
  sebab_perubahan   TEXT NOT NULL,
  nomor_bukti       TEXT,
  catatan           TEXT,
  created_at        TEXT NOT NULL DEFAULT (datetime('now')),
  FOREIGN KEY (tanah_id) REFERENCES tanah(tanah_id) ON DELETE RESTRICT,
  FOREIGN KEY (dari_pemilik_id) REFERENCES pemilik(pemilik_id) ON DELETE RESTRICT,
  FOREIGN KEY (ke_pemilik_id) REFERENCES pemilik(pemilik_id) ON DELETE RESTRICT
);
";
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }

        private static void MigrateDatabase(SqliteConnection conn)
        {
            // Fungsi helper untuk cek kolom sebelum nambahin
            void AddColumnIfNotExists(string table, string col, string type)
            {
                try
                {
                    // Cek apakah kolom sudah ada di tabel info
                    var checkCmd = conn.CreateCommand();
                    checkCmd.CommandText = $"SELECT COUNT(*) FROM pragma_table_info('{table}') WHERE name='{col}'";
                    var count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    // Kalau 0 berarti belum ada, sikat!
                    if (count == 0)
                    {
                        var addCmd = conn.CreateCommand();
                        addCmd.CommandText = $"ALTER TABLE {table} ADD COLUMN {col} {type};";
                        addCmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Gagal migrasi {table}.{col}: {ex.Message}");
                }
            }

            // Jalankan migrasi
            AddColumnIfNotExists("kepemilikan_tanah", "file_bukti", "TEXT");
            AddColumnIfNotExists("pemilik", "file_identitas", "TEXT");
        }
    }
}