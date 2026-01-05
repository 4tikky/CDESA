using CDesaDesktop.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;

namespace CDesaDesktop.Data
{
    public class TanahRepository
    {
        public int Insert(Tanah t)
        {
            Validate(t);

            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO tanah
(jenis_tanah, no_persil, huruf_bagian_persil, kelas_tanah,
 luas_ha, luas_da, luas_r, luas_s,
 iuran_ha, iuran_da, iuran_r, iuran_s,
 lokasi_keterangan, aktif, updated_at)
VALUES
($jenis, $persil, $huruf, $kelas,
 $lha, $lda, $lr, $ls,
 $iha, $ida, $ir, $is,
 $lokasi, $aktif, datetime('now'));
SELECT last_insert_rowid();
";
            BindParams(cmd, t);
            var id = (long)cmd.ExecuteScalar()!;
            return (int)id;
        }

        public void Update(Tanah t)
        {
            if (t.TanahId <= 0) throw new ArgumentException("ID tanah tidak valid.");
            Validate(t);

            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
UPDATE tanah
SET jenis_tanah=$jenis,
    no_persil=$persil,
    huruf_bagian_persil=$huruf,
    kelas_tanah=$kelas,
    luas_ha=$lha, luas_da=$lda, luas_r=$lr, luas_s=$ls,
    iuran_ha=$iha, iuran_da=$ida, iuran_r=$ir, iuran_s=$is,
    lokasi_keterangan=$lokasi,
    aktif=$aktif,
    updated_at=datetime('now')
WHERE tanah_id=$id;
";
            cmd.Parameters.AddWithValue("$id", t.TanahId);
            BindParams(cmd, t);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int tanahId)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM tanah WHERE tanah_id=$id;";
            cmd.Parameters.AddWithValue("$id", tanahId);
            cmd.ExecuteNonQuery();
        }

        public List<Tanah> GetAll(string? keyword = null, string? jenis = null, string? kelas = null, int? aktif = null)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT tanah_id, jenis_tanah, no_persil, huruf_bagian_persil, kelas_tanah,
       luas_ha, luas_da, luas_r, luas_s,
       iuran_ha, iuran_da, iuran_r, iuran_s,
       lokasi_keterangan, aktif
FROM tanah
WHERE ( $kw IS NULL OR no_persil LIKE '%'||$kw||'%' OR huruf_bagian_persil LIKE '%'||$kw||'%' OR lokasi_keterangan LIKE '%'||$kw||'%' )
  AND ( $jenis IS NULL OR jenis_tanah = $jenis )
  AND ( $kelas IS NULL OR kelas_tanah LIKE '%'||$kelas||'%' )
  AND ( $aktif IS NULL OR aktif = $aktif )
ORDER BY tanah_id DESC;
";
            cmd.Parameters.AddWithValue("$kw", (object?)NullIfEmpty(keyword) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$jenis", (object?)NullIfEmpty(jenis) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$kelas", (object?)NullIfEmpty(kelas) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$aktif", (object?)aktif ?? DBNull.Value);

            using var r = cmd.ExecuteReader();
            var list = new List<Tanah>();
            while (r.Read())
            {
                list.Add(new Tanah
                {
                    TanahId = r.GetInt32(0),
                    JenisTanah = r.GetString(1),
                    NoPersil = r.GetString(2),
                    HurufBagianPersil = r.IsDBNull(3) ? null : r.GetString(3),
                    KelasTanah = r.IsDBNull(4) ? null : r.GetString(4),

                    LuasHa = r.GetInt32(5),
                    LuasDa = r.GetInt32(6),
                    LuasR = r.GetInt32(7),
                    LuasS = r.GetInt32(8),

                    IuranHa = r.GetInt32(9),
                    IuranDa = r.GetInt32(10),
                    IuranR = r.GetInt32(11),
                    IuranS = r.GetInt32(12),

                    LokasiKeterangan = r.IsDBNull(13) ? null : r.GetString(13),
                    Aktif = r.GetInt32(14)
                });
            }
            return list;
        }

        private static void BindParams(SqliteCommand cmd, Tanah t)
        {
            cmd.Parameters.AddWithValue("$jenis", t.JenisTanah);
            cmd.Parameters.AddWithValue("$persil", t.NoPersil.Trim());
            cmd.Parameters.AddWithValue("$huruf", (object?)NullIfEmpty(t.HurufBagianPersil) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$kelas", (object?)NullIfEmpty(t.KelasTanah) ?? DBNull.Value);

            cmd.Parameters.AddWithValue("$lha", t.LuasHa);
            cmd.Parameters.AddWithValue("$lda", t.LuasDa);
            cmd.Parameters.AddWithValue("$lr", t.LuasR);
            cmd.Parameters.AddWithValue("$ls", t.LuasS);

            cmd.Parameters.AddWithValue("$iha", t.IuranHa);
            cmd.Parameters.AddWithValue("$ida", t.IuranDa);
            cmd.Parameters.AddWithValue("$ir", t.IuranR);
            cmd.Parameters.AddWithValue("$is", t.IuranS);

            cmd.Parameters.AddWithValue("$lokasi", (object?)NullIfEmpty(t.LokasiKeterangan) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$aktif", t.Aktif);
        }

        private static string? NullIfEmpty(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : s.Trim();

        private static void Validate(Tanah t)
        {
            if (string.IsNullOrWhiteSpace(t.NoPersil))
                throw new ArgumentException("No Persil wajib diisi.");

            if (t.JenisTanah != "SAWAH" && t.JenisTanah != "TANAH_KERING")
                throw new ArgumentException("Jenis tanah harus SAWAH atau TANAH_KERING.");

            // tidak boleh negatif
            if (t.LuasHa < 0 || t.LuasDa < 0 || t.LuasR < 0 || t.LuasS < 0)
                throw new ArgumentException("Luas tidak boleh negatif.");

            if (t.IuranHa < 0 || t.IuranDa < 0 || t.IuranR < 0 || t.IuranS < 0)
                throw new ArgumentException("Iuran tidak boleh negatif.");
        }

        public List<Tanah> GetByPemilikAktif(int pemilikId, string jenisTanah)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT t.tanah_id, t.jenis_tanah, t.no_persil, t.huruf_bagian_persil, t.kelas_tanah,
            t.luas_ha, t.luas_da, t.luas_r, t.luas_s,
            t.iuran_ha, t.iuran_da, t.iuran_r, t.iuran_s,
            t.lokasi_keterangan, t.aktif
        FROM tanah t
        JOIN kepemilikan_tanah k ON k.tanah_id = t.tanah_id
        WHERE k.pemilik_id = $pid
        AND k.aktif = 1
        AND t.jenis_tanah = $jenis
        ORDER BY t.no_persil, t.huruf_bagian_persil;
        ";
            cmd.Parameters.AddWithValue("$pid", pemilikId);
            cmd.Parameters.AddWithValue("$jenis", jenisTanah);

            using var r = cmd.ExecuteReader();
            var list = new List<Tanah>();
            while (r.Read())
            {
                list.Add(new Tanah
                {
                    TanahId = r.GetInt32(0),
                    JenisTanah = r.GetString(1),
                    NoPersil = r.GetString(2),
                    HurufBagianPersil = r.IsDBNull(3) ? null : r.GetString(3),
                    KelasTanah = r.IsDBNull(4) ? null : r.GetString(4),
                    LuasHa = r.GetInt32(5),
                    LuasDa = r.GetInt32(6),
                    LuasR = r.GetInt32(7),
                    LuasS = r.GetInt32(8),
                    IuranHa = r.GetInt32(9),
                    IuranDa = r.GetInt32(10),
                    IuranR = r.GetInt32(11),
                    IuranS = r.GetInt32(12),
                    LokasiKeterangan = r.IsDBNull(13) ? null : r.GetString(13),
                    Aktif = r.GetInt32(14),
                });
            }
            return list;
        }

    }
}
