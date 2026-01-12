using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace CDesaDesktop.Data
{
    public class DashboardStats
    {
        public int TotalPemilik { get; set; }
        public int TotalTanah { get; set; }
        public int TotalSawah { get; set; }
        public int TotalKering { get; set; }
        public int TotalMutasi { get; set; }
    }

    public class RecentMutasiRow
    {
        public string? Tanggal { get; set; }
        public string? NoPersil { get; set; }
        public string? KelasDesa { get; set; }
        public string? Dari { get; set; }
        public string? Ke { get; set; }
        public string? Sebab { get; set; }
    }

    public class DashboardRepository
    {
        public DashboardStats GetStats()
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            int ScalarInt(string sql)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                var v = cmd.ExecuteScalar();
                return v == null || v == DBNull.Value ? 0 : Convert.ToInt32(v);
            }

            return new DashboardStats
            {
                TotalPemilik = ScalarInt("SELECT COUNT(1) FROM pemilik;"),
                TotalTanah = ScalarInt("SELECT COUNT(1) FROM tanah;"),
                TotalSawah = ScalarInt("SELECT COUNT(1) FROM tanah WHERE jenis_tanah='SAWAH';"),
                TotalKering = ScalarInt("SELECT COUNT(1) FROM tanah WHERE jenis_tanah='TANAH_KERING';"),
                TotalMutasi = ScalarInt("SELECT COUNT(1) FROM mutasi_tanah;"),
            };
        }

        public List<RecentMutasiRow> GetRecentMutasi(int limit = 15)
        {
            using var conn = new SqliteConnection(Database.ConnectionString);
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT 
    m.tgl_perubahan,
    t.no_persil,
    t.kelas_desa,
    p1.nama AS dari_nama,
    p2.nama AS ke_nama,
    m.sebab_perubahan
FROM mutasi_tanah m
JOIN tanah t ON t.tanah_id = m.tanah_id
LEFT JOIN pemilik p1 ON p1.pemilik_id = m.dari_pemilik_id
LEFT JOIN pemilik p2 ON p2.pemilik_id = m.ke_pemilik_id
ORDER BY m.tgl_perubahan DESC
LIMIT $lim;
";
            cmd.Parameters.AddWithValue("$lim", limit);

            using var r = cmd.ExecuteReader();
            var list = new List<RecentMutasiRow>();
            while (r.Read())
            {
                list.Add(new RecentMutasiRow
                {
                    Tanggal = r.IsDBNull(0) ? "" : r.GetString(0),
                    NoPersil = r.IsDBNull(1) ? "" : r.GetString(1),
                    KelasDesa = r.IsDBNull(2) ? "" : r.GetString(2),
                    Dari = r.IsDBNull(3) ? "" : r.GetString(3),
                    Ke = r.IsDBNull(4) ? "" : r.GetString(4),
                    Sebab = r.IsDBNull(5) ? "" : r.GetString(5),
                });
            }
            return list;
        }
    }
}
