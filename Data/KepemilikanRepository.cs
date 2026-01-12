using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using CDesaDesktop.Models;

namespace CDesaDesktop.Data
{
    public class KepemilikanRepository
    {
        // Mengambil daftar tanah milik seseorang untuk ditampilkan di Grid
        public List<BukuCRow> GetTanahAktifByPemilik(int pemilikId, string jenisTanah)
        {
            var list = new List<BukuCRow>();
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            
            // Query kita update untuk mengambil kolom file_bukti
            cmd.CommandText = @"
                SELECT t.*, k.tanggal_mulai, k.keterangan, k.file_bukti
                FROM tanah t
                JOIN kepemilikan_tanah k ON t.tanah_id = k.tanah_id
                WHERE k.pemilik_id = @pid AND k.aktif = 1 AND t.jenis_tanah = @jenis
                ORDER BY t.no_persil ASC, t.kelas_desa ASC;";
            
            cmd.Parameters.AddWithValue("@pid", pemilikId);
            cmd.Parameters.AddWithValue("@jenis", jenisTanah);

            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                // Helper lokal untuk menangani null
                string SafeString(string col) => rd[col] is DBNull ? "" : rd[col].ToString() ?? "";
                
                list.Add(new BukuCRow
                {
                    TanahId = Convert.ToInt32(rd["tanah_id"]),
                    NoPersil = rd["no_persil"]?.ToString(),
                    Kelas = rd["kelas_desa"]?.ToString(),
                    IuranR = Convert.ToInt32(rd["iuran_r"]),
                    IuranS = Convert.ToInt32(rd["iuran_s"]),
                    
                    // Masukkan data ke properti baru
                    Keterangan = SafeString("keterangan"),
                    Tanggal = SafeString("tanggal_mulai"),
                    FileBukti = SafeString("file_bukti") 
                    // Properti 'Perubahan' akan otomatis terformat oleh Class Model
                });
            }
            return list;
        }

        // Set Pemilik Awal (Untuk data awal / letter C lama)
        public void SetPemilikAwal(int tanahId, int pemilikId, string tanggalMulai, string keterangan, string fileBukti)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO kepemilikan_tanah (tanah_id, pemilik_id, tanggal_mulai, keterangan, file_bukti, aktif)
                VALUES (@tid, @pid, @tgl, @ket, @file, 1);
            ";
            cmd.Parameters.AddWithValue("@tid", tanahId);
            cmd.Parameters.AddWithValue("@pid", pemilikId);
            cmd.Parameters.AddWithValue("@tgl", tanggalMulai);
            cmd.Parameters.AddWithValue("@ket", keterangan);
            cmd.Parameters.AddWithValue("@file", (object?)fileBukti ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        // --- FUNGSI MUTASI YANG SUDAH DIPERBAIKI ---
        public void Mutasi(int tanahId, int pemilikBaruId, string tanggal, string sebab, string fileBukti)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var trx = conn.BeginTransaction(); // Mulai Transaksi (All or Nothing)

            try
            {
                 // 1. Cari Pemilik Lama (Penting untuk log sejarah)
                int? pemilikLamaId = null;
                using (var getOld = conn.CreateCommand())
                {
                    getOld.Transaction = trx;
                    getOld.CommandText = @"SELECT pemilik_id FROM kepemilikan_tanah WHERE tanah_id=@tid AND aktif=1 LIMIT 1;";
                    getOld.Parameters.AddWithValue("@tid", tanahId);
                    var r = getOld.ExecuteScalar();
                    if (r != null && r != DBNull.Value) pemilikLamaId = Convert.ToInt32(r);
                }

                if (pemilikLamaId == null) throw new Exception("Tanah belum punya pemilik aktif (eror data).");
                if (pemilikLamaId.Value == pemilikBaruId) throw new Exception("Pemilik baru sama dengan pemilik lama.");

                // 2. Nonaktifkan kepemilikan lama
                using (var close = conn.CreateCommand())
                {
                    close.Transaction = trx;
                    close.CommandText = "UPDATE kepemilikan_tanah SET aktif=0, tanggal_selesai=@tgl WHERE tanah_id=@tid AND aktif=1;";
                    close.Parameters.AddWithValue("@tgl", tanggal);
                    close.Parameters.AddWithValue("@tid", tanahId);
                    close.ExecuteNonQuery();
                }

                // 3. Masukkan kepemilikan baru
                using (var ins = conn.CreateCommand())
                {
                    ins.Transaction = trx;
                    ins.CommandText = @"
                        INSERT INTO kepemilikan_tanah (tanah_id, pemilik_id, tanggal_mulai, keterangan, file_bukti, aktif)
                        VALUES (@tid, @pid, @tgl, @sebab, @file, 1);
                    ";
                    ins.Parameters.AddWithValue("@tid", tanahId);
                    ins.Parameters.AddWithValue("@pid", pemilikBaruId);
                    ins.Parameters.AddWithValue("@tgl", tanggal);
                    ins.Parameters.AddWithValue("@sebab", sebab);
                    ins.Parameters.AddWithValue("@file", (object?)fileBukti ?? DBNull.Value);
                    ins.ExecuteNonQuery();
                }

                // 4. [PENTING] Catat ke tabel LOG MUTASI (Agar sejarah transaksi "Dari Siapa -> Ke Siapa" terekam)
                using (var log = conn.CreateCommand())
                {
                    log.Transaction = trx;
                    log.CommandText = @"
                        INSERT INTO mutasi_tanah (tanah_id, dari_pemilik_id, ke_pemilik_id, tgl_perubahan, sebab_perubahan, nomor_bukti)
                        VALUES (@tid, @oldPid, @newPid, @tgl, @sebab, @bukti);
                    ";
                    log.Parameters.AddWithValue("@tid", tanahId);
                    log.Parameters.AddWithValue("@oldPid", pemilikLamaId);
                    log.Parameters.AddWithValue("@newPid", pemilikBaruId);
                    log.Parameters.AddWithValue("@tgl", tanggal);
                    log.Parameters.AddWithValue("@sebab", sebab);
                    log.Parameters.AddWithValue("@bukti", (object?)fileBukti ?? DBNull.Value);
                    log.ExecuteNonQuery();
                }

                trx.Commit(); // Simpan permanen
            }
            catch 
            { 
                trx.Rollback(); // Batalkan semua jika ada eror
                throw; 
            }
        }
        
        // Mengambil Riwayat (Untuk Detail Tanah)
        public List<RiwayatRow> GetRiwayatByTanah(int tanahId)
        {
            var list = new List<RiwayatRow>();
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT p.nama, k.tanggal_mulai, k.tanggal_selesai, k.keterangan, k.aktif, k.file_bukti
                FROM kepemilikan_tanah k JOIN pemilik p ON p.pemilik_id = k.pemilik_id
                WHERE k.tanah_id = @tid ORDER BY k.tanggal_mulai ASC;";
            cmd.Parameters.AddWithValue("@tid", tanahId);
            
            using var rd = cmd.ExecuteReader();
            int no = 1;
            while (rd.Read())
            {
                list.Add(new RiwayatRow {
                    No = no++,
                    NamaPemilik = rd["nama"].ToString(),
                    Periode = rd["tanggal_mulai"].ToString(),
                    Keterangan = rd["keterangan"].ToString(),
                    Status = Convert.ToInt32(rd["aktif"]) == 1 ? "Aktif" : "Lama",
                    // Simpan nama file agar UI bisa membukanya
                    FileBukti = rd["file_bukti"] is DBNull ? null : rd["file_bukti"].ToString()
                });
            }
            return list;
        }

        public int? GetPemilikAktifIdByTanah(int tanahId)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT pemilik_id FROM kepemilikan_tanah 
                                WHERE tanah_id=@tid AND aktif=1 
                                LIMIT 1;";
            cmd.Parameters.AddWithValue("@tid", tanahId);

            var r = cmd.ExecuteScalar();
            if (r == null || r == DBNull.Value) return null;
            return Convert.ToInt32(r);
        }

        public void AttachIfVacant(int tanahId, int pemilikId, string tanggalMulai, string keterangan, string fileBukti)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var trx = conn.BeginTransaction();

            try
            {
                // cek apakah tanah sudah punya pemilik aktif
                using (var cek = conn.CreateCommand())
                {
                    cek.Transaction = trx;
                    cek.CommandText = "SELECT COUNT(1) FROM kepemilikan_tanah WHERE tanah_id=@tid AND aktif=1;";
                    cek.Parameters.AddWithValue("@tid", tanahId);
                    var count = Convert.ToInt32(cek.ExecuteScalar() ?? 0);

                    if (count > 0)
                        throw new Exception("Tanah ini sudah punya pemilik aktif. Gunakan fitur Mutasi untuk pindah kepemilikan.");
                }

                // kalau belum ada pemilik aktif -> set pemilik awal
                using (var ins = conn.CreateCommand())
                {
                    ins.Transaction = trx;
                    ins.CommandText = @"
                        INSERT INTO kepemilikan_tanah (tanah_id, pemilik_id, tanggal_mulai, keterangan, file_bukti, aktif)
                        VALUES (@tid, @pid, @tgl, @ket, @file, 1);
                    ";
                    ins.Parameters.AddWithValue("@tid", tanahId);
                    ins.Parameters.AddWithValue("@pid", pemilikId);
                    ins.Parameters.AddWithValue("@tgl", tanggalMulai);
                    ins.Parameters.AddWithValue("@ket", keterangan);
                    ins.Parameters.AddWithValue("@file", (object?)fileBukti ?? DBNull.Value);
                    ins.ExecuteNonQuery();
                }

                trx.Commit();
            }
            catch
            {
                trx.Rollback();
                throw;
            }
        }

    }

    // Helper Class kecil untuk nampung data riwayat
    public class RiwayatRow {
        public int No { get; set; }
        public string? NamaPemilik { get; set; }
        public string? Periode { get; set; }
        public string? Keterangan { get; set; }
        public string? Status { get; set; }
        public string? FileBukti { get; set; }
        
        // Properti tampilan untuk Grid
        public string BuktiTeks => string.IsNullOrEmpty(FileBukti) ? "Tidak ada" : "Ada File 📎";
    }
    
}