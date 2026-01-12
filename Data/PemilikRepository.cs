using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using CDesaDesktop.Models;

namespace CDesaDesktop.Data
{
    public class PemilikRepository
    {
        // 1. METHOD BARU (AND LOGIC) - Untuk PemilikPage (Filter Spesifik)
        public List<Pemilik> GetByFilter(string? nama, string? nomor, string? alamat)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            string sql = "SELECT * FROM pemilik WHERE 1=1";

            if (!string.IsNullOrWhiteSpace(nama))   sql += " AND nama LIKE @nama";
            if (!string.IsNullOrWhiteSpace(nomor))  sql += " AND nomor_wajib_iuran LIKE @nomor";
            if (!string.IsNullOrWhiteSpace(alamat)) sql += " AND tempat_tinggal LIKE @alamat";

            sql += " ORDER BY nama ASC";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;

            if (!string.IsNullOrWhiteSpace(nama))   cmd.Parameters.AddWithValue("@nama", $"%{nama}%");
            if (!string.IsNullOrWhiteSpace(nomor))  cmd.Parameters.AddWithValue("@nomor", $"%{nomor}%");
            if (!string.IsNullOrWhiteSpace(alamat)) cmd.Parameters.AddWithValue("@alamat", $"%{alamat}%");

            return ExecuteQuery(cmd);
        }

        // 2. METHOD LAMA (OR LOGIC) - Agar Form Lain (BukuC, Tanah, dll) Tidak Error
        public List<Pemilik> GetAll(string? search = null)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            string sql = "SELECT * FROM pemilik";
            
            // Logika Search Umum: Nama ATAU Nomor ATAU Alamat
            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " WHERE nama LIKE @s OR nomor_wajib_iuran LIKE @s OR tempat_tinggal LIKE @s";
            }
            
            sql += " ORDER BY nama ASC";

            using var cmd = conn.CreateCommand();
            cmd.CommandText = sql;

            if (!string.IsNullOrWhiteSpace(search))
            {
                cmd.Parameters.AddWithValue("@s", $"%{search}%");
            }

            return ExecuteQuery(cmd);
        }

        // Helper private biar codingan ga berulang
        private List<Pemilik> ExecuteQuery(SqliteCommand cmd)
        {
            var list = new List<Pemilik>();
            using var rd = cmd.ExecuteReader();

            int idxId = rd.GetOrdinal("pemilik_id");
            int idxNama = rd.GetOrdinal("nama");
            
            // Safe check kolom optional
            int idxNo = -1; try { idxNo = rd.GetOrdinal("nomor_wajib_iuran"); } catch { }
            int idxTpt = -1; try { idxTpt = rd.GetOrdinal("tempat_tinggal"); } catch { }
            int idxFile = -1; try { idxFile = rd.GetOrdinal("file_identitas"); } catch { }

            while (rd.Read())
            {
                string? valNo = (idxNo != -1 && !rd.IsDBNull(idxNo)) ? rd.GetString(idxNo) : null;
                string? valTpt = (idxTpt != -1 && !rd.IsDBNull(idxTpt)) ? rd.GetString(idxTpt) : null;
                string? valFile = (idxFile != -1 && !rd.IsDBNull(idxFile)) ? rd.GetString(idxFile) : null;

                list.Add(new Pemilik
                {
                    PemilikId = rd.GetInt32(idxId),
                    Nama = rd.GetString(idxNama),
                    NomorWajibIuran = valNo,
                    TempatTinggal = valTpt,
                    FileBukti = valFile
                });
            }
            return list;
        }

        public void Insert(Pemilik p)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"INSERT INTO pemilik (nama, nomor_wajib_iuran, tempat_tinggal, file_identitas) VALUES (@n, @no, @a, @f)";
            cmd.Parameters.AddWithValue("@n", p.Nama);
            cmd.Parameters.AddWithValue("@no", (object?)p.NomorWajibIuran ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@a", (object?)p.TempatTinggal ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@f", (object?)p.FileBukti ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Update(Pemilik p)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"UPDATE pemilik SET nama=@n, nomor_wajib_iuran=@no, tempat_tinggal=@a, file_identitas=@f, updated_at=datetime('now') WHERE pemilik_id=@id";
            cmd.Parameters.AddWithValue("@id", p.PemilikId);
            cmd.Parameters.AddWithValue("@n", p.Nama);
            cmd.Parameters.AddWithValue("@no", (object?)p.NomorWajibIuran ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@a", (object?)p.TempatTinggal ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@f", (object?)p.FileBukti ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        public void Delete(int id)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM pemilik WHERE pemilik_id = @id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
        }
    }
}