using CDesaDesktop.Models;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;

namespace CDesaDesktop.Data
{
    public class PemilikRepository
    {
        public int Insert(Pemilik p)
        {
            if (string.IsNullOrWhiteSpace(p.Nama))
                throw new ArgumentException("Nama wajib diisi.");

            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
INSERT INTO pemilik
(nama, nomor_wajib_iuran, tempat_tinggal, alamat_detail, dusun_id, rt, rw, nik, no_hp, updated_at)
VALUES
($nama, $nomor, $tempat, $alamat, $dusun, $rt, $rw, $nik, $hp, datetime('now'));
SELECT last_insert_rowid();
";
            cmd.Parameters.AddWithValue("$nama", p.Nama.Trim());
            cmd.Parameters.AddWithValue("$nomor", (object?)p.NomorWajibIuran ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$tempat", (object?)p.TempatTinggal ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$alamat", (object?)p.AlamatDetail ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$dusun", (object?)p.DusunId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$rt", (object?)p.Rt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$rw", (object?)p.Rw ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$nik", (object?)p.Nik ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$hp", (object?)p.NoHp ?? DBNull.Value);

            var id = (long)cmd.ExecuteScalar()!;
            return (int)id;
        }

        public List<Pemilik> GetAll(string? keyword = null)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT pemilik_id, nama, nomor_wajib_iuran, tempat_tinggal, alamat_detail, dusun_id, rt, rw, nik, no_hp
FROM pemilik
WHERE ($kw IS NULL OR nama LIKE '%' || $kw || '%' OR nomor_wajib_iuran LIKE '%' || $kw || '%')
ORDER BY nama ASC;
";
            cmd.Parameters.AddWithValue("$kw", (object?)keyword ?? DBNull.Value);

            using var reader = cmd.ExecuteReader();
            var list = new List<Pemilik>();
            while (reader.Read())
            {
                list.Add(new Pemilik
                {
                    PemilikId = reader.GetInt32(0),
                    Nama = reader.GetString(1),
                    NomorWajibIuran = reader.IsDBNull(2) ? null : reader.GetString(2),
                    TempatTinggal = reader.IsDBNull(3) ? null : reader.GetString(3),
                    AlamatDetail = reader.IsDBNull(4) ? null : reader.GetString(4),
                    DusunId = reader.IsDBNull(5) ? null : reader.GetInt32(5),
                    Rt = reader.IsDBNull(6) ? null : reader.GetString(6),
                    Rw = reader.IsDBNull(7) ? null : reader.GetString(7),
                    Nik = reader.IsDBNull(8) ? null : reader.GetString(8),
                    NoHp = reader.IsDBNull(9) ? null : reader.GetString(9),
                });
            }
            return list;
        }
        public void Update(Pemilik p)
        {
            if (p.PemilikId <= 0) throw new ArgumentException("ID pemilik tidak valid.");
            if (string.IsNullOrWhiteSpace(p.Nama)) throw new ArgumentException("Nama wajib diisi.");

            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        UPDATE pemilik
        SET nama=$nama,
            nomor_wajib_iuran=$nomor,
            tempat_tinggal=$tempat,
            updated_at=datetime('now')
        WHERE pemilik_id=$id;
        ";
            cmd.Parameters.AddWithValue("$id", p.PemilikId);
            cmd.Parameters.AddWithValue("$nama", p.Nama.Trim());
            cmd.Parameters.AddWithValue("$nomor", (object?)p.NomorWajibIuran ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$tempat", (object?)p.TempatTinggal ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int pemilikId)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM pemilik WHERE pemilik_id=$id;";
            cmd.Parameters.AddWithValue("$id", pemilikId);
            cmd.ExecuteNonQuery();
        }

        public List<BukuCRow> GetBukuCByPemilik(int pemilikId, string jenisTanah)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT
        t.tanah_id,
        t.no_persil,
        t.huruf_bagian_persil,
        t.kelas_tanah,
        t.luas_ha, t.luas_da, t.luas_r, t.luas_s,
        t.iuran_ha, t.iuran_da, t.iuran_r, t.iuran_s,
        COALESCE(k.sebab,'') || CASE WHEN k.tanggal IS NULL THEN '' ELSE ' - ' || k.tanggal END AS perubahan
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
            var list = new List<BukuCRow>();
            while (r.Read())
            {
                list.Add(new BukuCRow
                {
                    TanahId = r.GetInt32(0),
                    NoPersil = r.IsDBNull(1) ? null : r.GetString(1),
                    Huruf = r.IsDBNull(2) ? null : r.GetString(2),
                    Kelas = r.IsDBNull(3) ? null : r.GetString(3),

                    LuasHa = r.GetInt32(4),
                    LuasDa = r.GetInt32(5),
                    LuasR  = r.GetInt32(6),
                    LuasS  = r.GetInt32(7),

                    IuranHa = r.GetInt32(8),
                    IuranDa = r.GetInt32(9),
                    IuranR  = r.GetInt32(10),
                    IuranS  = r.GetInt32(11),

                    Perubahan = r.IsDBNull(12) ? null : r.GetString(12)
                });
            }
            return list;
        }

    }
}
