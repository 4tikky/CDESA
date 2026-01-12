namespace CDesaDesktop.Models
{
    public class Pemilik
    {
        public int PemilikId { get; set; }
        public string Nama { get; set; } = string.Empty;
        public string? NomorWajibIuran { get; set; } // Nomor C
        public string? TempatTinggal { get; set; }
        public string? AlamatDetail { get; set; }
        public string? FileBukti { get; set; } 

        public string? FileIdentitas { get; set; }
    }
}