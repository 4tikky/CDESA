namespace CDesaDesktop.Models
{
    public class Tanah
    {
        public int TanahId { get; set; }

        // "SAWAH" / "TANAH_KERING"
        public string JenisTanah { get; set; } = "SAWAH";

        public string NoPersil { get; set; } = "";
        public string? HurufBagianPersil { get; set; }
        public string? KelasTanah { get; set; }

        public int LuasHa { get; set; }
        public int LuasDa { get; set; }
        public int LuasR { get; set; }
        public int LuasS { get; set; }

        public int IuranHa { get; set; }
        public int IuranDa { get; set; }
        public int IuranR { get; set; }
        public int IuranS { get; set; }

        public string? LokasiKeterangan { get; set; }

        // 1 aktif, 0 nonaktif
        public int Aktif { get; set; } = 1;
    }
}
