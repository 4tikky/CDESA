namespace CDesaDesktop.Models
{
    public class BukuCRow
    {
        public int TanahId { get; set; }
        public string? NoPersil { get; set; }
        public string? Kelas { get; set; }

        public int LuasHa { get; set; }
        public int LuasDa { get; set; }

        public int IuranR { get; set; }
        public int IuranS { get; set; }

        // --- Data Mentah ---
        public string? Keterangan { get; set; }
        public string? Tanggal { get; set; }
        public string? FileBukti { get; set; } 

        // --- Properti Tampilan (Hybrid: Support Lama & Baru) ---
        public string Perubahan 
        {
            get 
            {
                // Logika Baru: Jika Tanggal diisi (oleh KepemilikanRepository), kita format ulang
                if (!string.IsNullOrEmpty(Tanggal) || !string.IsNullOrEmpty(FileBukti))
                {
                    string icon = !string.IsNullOrEmpty(FileBukti) ? " 📷" : "";
                    string tgl = !string.IsNullOrEmpty(Tanggal) ? $" ({Tanggal})" : "";
                    return $"{Keterangan}{tgl}{icon}";
                }
                
                // Logika Lama: Jika Tanggal kosong (artinya dari PemilikRepository lama),
                // tampilkan Keterangan apa adanya karena sudah berisi string lengkap.
                return Keterangan ?? "";
            }
            set 
            {
                // Kompatibilitas: Jika kode lama (PemilikRepository) mencoba mengisi properti ini,
                // kita tampung nilainya ke dalam Keterangan.
                Keterangan = value;
            }
        }
    }
}