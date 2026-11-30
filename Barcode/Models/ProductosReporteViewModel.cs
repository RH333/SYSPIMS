namespace Barcode.Models
{
    public class ProductosReporteViewModel
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int Stock { get; set; }
        public decimal Precio { get; set; }
        public string Rendija { get; set; } = string.Empty;
    }
}
