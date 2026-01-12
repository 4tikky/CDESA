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
(jenis_tanah, no_persil, kelas_desa,
 luas_ha, luas_da, iuran_r, iuran_s,
 lokasi_keterangan, aktif, updated_at)
VALUES
($jenis, $persil, $kelas,
 $lha, $lda, $ir, $is,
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
    kelas_desa=$kelas,
    luas_ha=$lha, luas_da=$lda,
    iuran_r=$ir, iuran_s=$is,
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

        public List<Tanah> GetAll(string? noPersil = null, string? lokasi = null,string? jenis = null, string? kelas = null, int? aktif = null)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT tanah_id, jenis_tanah, no_persil, kelas_desa,
       luas_ha, luas_da,
       iuran_r, iuran_s,
       lokasi_keterangan, aktif
FROM tanah
WHERE ( $noPersil IS NULL OR no_persil LIKE '%'||$noPersil||'%' OR kelas_desa LIKE '%'||$noPersil||'%' )
  AND ( $lokasi IS NULL OR lokasi_keterangan LIKE '%'||$lokasi||'%' )
  AND ( $jenis IS NULL OR jenis_tanah = $jenis )
  AND ( $kelas IS NULL OR kelas_desa LIKE '%'||$kelas||'%' )
  AND ( $aktif IS NULL OR aktif = $aktif )
ORDER BY tanah_id DESC;
";
            cmd.Parameters.AddWithValue("$noPersil", (object?)NullIfEmpty(noPersil) ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$lokasi", (object?)NullIfEmpty(lokasi) ?? DBNull.Value);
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
                    KelasDesa = r.IsDBNull(3) ? null : r.GetString(3),

                    LuasHa = r.GetInt32(4),
                    LuasDa = r.GetInt32(5),

                    IuranR = r.GetInt32(6),
                    IuranS = r.GetInt32(7),

                    LokasiKeterangan = r.IsDBNull(8) ? null : r.GetString(8),
                    Aktif = r.GetInt32(9),
                });
            }
            return list;
        }

        private static void BindParams(SqliteCommand cmd, Tanah t)
        {
            cmd.Parameters.AddWithValue("$jenis", t.JenisTanah);
            cmd.Parameters.AddWithValue("$persil", t.NoPersil.Trim());
            cmd.Parameters.AddWithValue("$kelas", (object?)NullIfEmpty(t.KelasDesa) ?? DBNull.Value);

            cmd.Parameters.AddWithValue("$lha", t.LuasHa);
            cmd.Parameters.AddWithValue("$lda", t.LuasDa);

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
            if (t.LuasHa < 0 || t.LuasDa < 0)
                throw new ArgumentException("Luas tidak boleh negatif.");

            if (t.IuranR < 0 || t.IuranS < 0)
                throw new ArgumentException("Iuran tidak boleh negatif.");
        }

        public List<Tanah> GetByPemilikAktif(int pemilikId, string jenisTanah)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT t.tanah_id, t.jenis_tanah, t.no_persil, t.kelas_desa,
            t.luas_ha, t.luas_da,
            t.iuran_r, t.iuran_s,
            t.lokasi_keterangan, t.aktif
        FROM tanah t
        JOIN kepemilikan_tanah k ON k.tanah_id = t.tanah_id
        WHERE k.pemilik_id = $pid
        AND k.aktif = 1
        AND t.jenis_tanah = $jenis
        ORDER BY t.no_persil, t.kelas_desa;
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
                    KelasDesa = r.IsDBNull(3) ? null : r.GetString(3),
                    LuasHa = r.GetInt32(4),
                    LuasDa = r.GetInt32(5),
                    IuranR = r.GetInt32(6),
                    IuranS = r.GetInt32(7),
                    LokasiKeterangan = r.IsDBNull(8) ? null : r.GetString(8),
                    Aktif = r.GetInt32(9),
                });
            }
            return list;
        }

    }
}
