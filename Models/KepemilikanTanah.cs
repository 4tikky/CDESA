namespace CDesaDesktop.Models
{
    public class KepemilikanTanah
    {
        public int KepemilikanId { get; set; }
        public int TanahId { get; set; }
        public int PemilikId { get; set; }
        public string TanggalMulai { get; set; } = "";
        public string? TanggalSelesai { get; set; }
        public string? Keterangan { get; set; }
        public int Aktif { get; set; }
    }
}
