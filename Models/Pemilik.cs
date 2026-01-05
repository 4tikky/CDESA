namespace CDesaDesktop.Models
{
    public class Pemilik
    {
        public int PemilikId { get; set; }
        public string Nama { get; set; } = "";
        public string? NomorWajibIuran { get; set; }
        public string? TempatTinggal { get; set; }
        public string? AlamatDetail { get; set; }
        public int? DusunId { get; set; }
        public string? Rt { get; set; }
        public string? Rw { get; set; }
        public string? Nik { get; set; }
        public string? NoHp { get; set; }
    }
}
