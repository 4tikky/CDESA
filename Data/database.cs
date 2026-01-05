using Microsoft.Data.Sqlite;
using System;
using System.IO;

namespace CDesaDesktop.Data
{
    public static class Database
    {
        private static readonly string AppDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CDesaDesktop");

        public static readonly string DataDir = Path.Combine(AppDir, "data");
        public static readonly string UploadDir = Path.Combine(AppDir, "uploads");
        private static readonly string DbPath = Path.Combine(DataDir, "cdesa.db");

        public static string ConnectionString => $"Data Source={DbPath}";

        public static void Initialize()
        {
            Directory.CreateDirectory(DataDir);
            Directory.CreateDirectory(UploadDir);

            using var conn = new SqliteConnection(ConnectionString);
            conn.Open();

            // Important: enable FK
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
  nama               TEXT NOT NULL,
  nomor_wajib_iuran   TEXT,
  tempat_tinggal      TEXT,
  alamat_detail       TEXT,
  dusun_id            INTEGER,
  rt                  TEXT,
  rw                  TEXT,
  nik                 TEXT,
  no_hp               TEXT,
  created_at          TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at          TEXT NOT NULL DEFAULT (datetime('now')),
  FOREIGN KEY (dusun_id) REFERENCES dusun(dusun_id)
);


CREATE INDEX IF NOT EXISTS idx_pemilik_nama ON pemilik(nama);
CREATE INDEX IF NOT EXISTS idx_pemilik_nomor ON pemilik(nomor_wajib_iuran);

CREATE TABLE IF NOT EXISTS kepemilikan_tanah (
    kepemilikan_id INTEGER PRIMARY KEY AUTOINCREMENT,
    tanah_id INTEGER NOT NULL,
    pemilik_id INTEGER NOT NULL,
    tanggal_mulai TEXT NOT NULL,
    tanggal_selesai TEXT NULL,
    keterangan TEXT NULL,
    file_bukti TEXT NULL,
    aktif INTEGER NOT NULL DEFAULT 1,
    created_at TEXT NOT NULL DEFAULT (datetime('now')),
    updated_at TEXT NOT NULL DEFAULT (datetime('now')),

    FOREIGN KEY (tanah_id) REFERENCES tanah(tanah_id),
    FOREIGN KEY (pemilik_id) REFERENCES pemilik(pemilik_id)
);

CREATE INDEX IF NOT EXISTS idx_kepemilikan_tanah_tanah ON kepemilikan_tanah(tanah_id);
CREATE INDEX IF NOT EXISTS idx_kepemilikan_tanah_pemilik ON kepemilikan_tanah(pemilik_id);

CREATE TABLE IF NOT EXISTS tanah (
  tanah_id              INTEGER PRIMARY KEY AUTOINCREMENT,
  jenis_tanah           TEXT NOT NULL CHECK (jenis_tanah IN ('SAWAH','TANAH_KERING')),
  no_persil             TEXT NOT NULL,
  huruf_bagian_persil   TEXT,
  kelas_tanah           TEXT,
  luas_ha               INTEGER NOT NULL DEFAULT 0,
  luas_da               INTEGER NOT NULL DEFAULT 0,
  luas_r                INTEGER NOT NULL DEFAULT 0,
  luas_s                INTEGER NOT NULL DEFAULT 0,
  iuran_ha              INTEGER NOT NULL DEFAULT 0,
  iuran_da              INTEGER NOT NULL DEFAULT 0,
  iuran_r               INTEGER NOT NULL DEFAULT 0,
  iuran_s               INTEGER NOT NULL DEFAULT 0,
  lokasi_keterangan     TEXT,
  aktif                 INTEGER NOT NULL DEFAULT 1 CHECK (aktif IN (0,1)),
  created_at            TEXT NOT NULL DEFAULT (datetime('now')),
  updated_at            TEXT NOT NULL DEFAULT (datetime('now')),
  UNIQUE (jenis_tanah, no_persil, huruf_bagian_persil)
);

CREATE INDEX IF NOT EXISTS idx_tanah_persil ON tanah(no_persil);
CREATE INDEX IF NOT EXISTS idx_tanah_jenis ON tanah(jenis_tanah);
CREATE INDEX IF NOT EXISTS idx_tanah_kelas ON tanah(kelas_tanah);

CREATE TABLE IF NOT EXISTS kepemilikan (
  kepemilikan_id     INTEGER PRIMARY KEY AUTOINCREMENT,
  tanah_id           INTEGER NOT NULL,
  pemilik_id         INTEGER NOT NULL,
  tgl_mulai          TEXT NOT NULL,
  tgl_selesai        TEXT,
  dasar_perubahan    TEXT,
  catatan            TEXT,
  created_at         TEXT NOT NULL DEFAULT (datetime('now')),
  FOREIGN KEY (tanah_id) REFERENCES tanah(tanah_id) ON DELETE RESTRICT,
  FOREIGN KEY (pemilik_id) REFERENCES pemilik(pemilik_id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS idx_kepemilikan_tanah ON kepemilikan(tanah_id);
CREATE INDEX IF NOT EXISTS idx_kepemilikan_pemilik ON kepemilikan(pemilik_id);

CREATE UNIQUE INDEX IF NOT EXISTS uq_kepemilikan_aktif_per_tanah
ON kepemilikan(tanah_id)
WHERE tgl_selesai IS NULL;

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


CREATE INDEX IF NOT EXISTS idx_mutasi_tanah ON mutasi_tanah(tanah_id);
CREATE INDEX IF NOT EXISTS idx_mutasi_tanggal ON mutasi_tanah(tgl_perubahan);
";
            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
        private static void MigrateDatabase(SqliteConnection conn)
        {
            try
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "ALTER TABLE kepemilikan_tanah ADD COLUMN file_bukti TEXT;";
                cmd.ExecuteNonQuery();
            }
            catch { 
                // Error diabaikan: artinya kolom sudah ada
            }
        }
    }
}
