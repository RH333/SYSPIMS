namespace Barcode.Models
{
    public class PosicionesReporteViewModel
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public string RendijaOrigen { get; set; } = string.Empty;
        public string Rendija { get; set; } = string.Empty;
        public DateTime FechaHora { get; set; }
        public string Usuario { get; set; } = string.Empty;
    }
}
