namespace CDesaDesktop.Models
{
    public class Tanah
    {
        public int TanahId { get; set; }

        // "SAWAH" / "TANAH_KERING"
        public string JenisTanah { get; set; } = "SAWAH";

        public string NoPersil { get; set; } = "";
        public string? KelasDesa { get; set; }

        public int LuasHa { get; set; }
        public int LuasDa { get; set; }

        public int IuranR { get; set; }
        public int IuranS { get; set; }

        public string? LokasiKeterangan { get; set; }

        // 1 aktif, 0 nonaktif
        public int Aktif { get; set; } = 1;
    }
}
