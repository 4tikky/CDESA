namespace CDesaDesktop.Models
{
    public class BukuCRow
    {
        public string? NoPersil { get; set; }
        public string? Huruf { get; set; }
        public string? Kelas { get; set; }

        public int LuasHa { get; set; }
        public int LuasDa { get; set; }
        public int LuasR { get; set; }
        public int LuasS { get; set; }

        public int IuranHa { get; set; }
        public int IuranDa { get; set; }
        public int IuranR { get; set; }
        public int IuranS { get; set; }

        public string? Perubahan { get; set; }   // "Sebab - yyyy-mm-dd"
        public int TanahId { get; set; }         // penting buat mutasi dari baris ini
    }
}
