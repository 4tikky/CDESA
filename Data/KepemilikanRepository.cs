using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using CDesaDesktop.Models;

namespace CDesaDesktop.Data
{
    public class KepemilikanRepository
    {
        // ... (Method GetTanahAktifByPemilik TETAP SAMA) ...

        public List<BukuCRow> GetTanahAktifByPemilik(int pemilikId, string jenisTanah)
        {
            var list = new List<BukuCRow>();
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT t.*, k.tanggal_mulai, k.keterangan, k.file_bukti
                FROM tanah t
                JOIN kepemilikan_tanah k ON t.tanah_id = k.tanah_id
                WHERE k.pemilik_id = @pid AND k.aktif = 1 AND t.jenis_tanah = @jenis
                ORDER BY t.no_persil ASC, t.huruf_bagian_persil ASC;";
            cmd.Parameters.AddWithValue("@pid", pemilikId);
            cmd.Parameters.AddWithValue("@jenis", jenisTanah);

            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                string SafeString(string col) => rd[col] is DBNull ? "" : rd[col].ToString() ?? "";
                int SafeInt(string col) => rd[col] is DBNull ? 0 : Convert.ToInt32(rd[col]);

                string sebab = SafeString("keterangan");
                string tgl = SafeString("tanggal_mulai");
                // Simpan info bukti di field perubahan jika perlu, atau buat field baru di Model
                string bukti = SafeString("file_bukti") == "" ? "" : "📷";
                list.Add(new BukuCRow
                {
                    TanahId = Convert.ToInt32(rd["tanah_id"]),
                    NoPersil = rd["no_persil"]?.ToString(),
                    Huruf = rd["huruf_bagian_persil"]?.ToString(),
                    Kelas = rd["kelas_tanah"]?.ToString(),
                    LuasHa = Convert.ToInt32(rd["luas_ha"]),
                    LuasDa = Convert.ToInt32(rd["luas_da"]),
                    LuasR = Convert.ToInt32(rd["luas_r"]),
                    LuasS = Convert.ToInt32(rd["luas_s"]),
                    IuranR = Convert.ToInt32(rd["iuran_r"]),
                    // Tampilkan icon kamera kalau ada foto
                    Perubahan = $"{sebab} ({tgl}) {bukti}"
                });
            }
            return list;
        }

        // ========== SET PEMILIK AWAL (Update parameter) ==========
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

        // ========== MUTASI (Update parameter) ==========
        public void Mutasi(int tanahId, int pemilikBaruId, string tanggal, string sebab, string fileBukti)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var trx = conn.BeginTransaction();

            try
            {
                // ... (Logic Cek Pemilik Lama & Nonaktifkan Lama TETAP SAMA) ...
                
                 // 1. Cek pemilik lama
                int? pemilikLamaId = null;
                using (var getOld = conn.CreateCommand())
                {
                    getOld.Transaction = trx;
                    getOld.CommandText = @"SELECT pemilik_id FROM kepemilikan_tanah WHERE tanah_id=@tid AND aktif=1 LIMIT 1;";
                    getOld.Parameters.AddWithValue("@tid", tanahId);
                    var r = getOld.ExecuteScalar();
                    if (r != null && r != DBNull.Value) pemilikLamaId = Convert.ToInt32(r);
                }

                if (pemilikLamaId == null) throw new Exception("Tanah belum punya pemilik aktif.");
                if (pemilikLamaId.Value == pemilikBaruId) throw new Exception("Pemilik baru sama dengan lama.");

                // 2. Nonaktifkan lama
                using (var close = conn.CreateCommand())
                {
                    close.Transaction = trx;
                    close.CommandText = "UPDATE kepemilikan_tanah SET aktif=0, tanggal_selesai=@tgl WHERE tanah_id=@tid AND aktif=1;";
                    close.Parameters.AddWithValue("@tgl", tanggal);
                    close.Parameters.AddWithValue("@tid", tanahId);
                    close.ExecuteNonQuery();
                }

                // 3. Insert Baru (DENGAN FILE BUKTI)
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

                trx.Commit();
            }
            catch { trx.Rollback(); throw; }
        }
        
        // ... (GetRiwayatByTanah juga bisa ditampilkan file buktinya nanti) ...
        public List<object> GetRiwayatByTanah(int tanahId)
        {
            var list = new List<object>();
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
                string status = Convert.ToInt32(rd["aktif"]) == 1 ? "Aktif" : "Lama";
                string file = rd["file_bukti"] is DBNull ? "Tidak ada" : "Ada File 📎";
                list.Add(new { No = no++, NamaPemilik = rd["nama"], Periode = rd["tanggal_mulai"], Keterangan = rd["keterangan"], Status = status, Bukti = file });
            }
            return list;
        }
    }
}