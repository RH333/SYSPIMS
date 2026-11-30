namespace Barcode.Models
{
    public class IngresoReporteViewModel
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int CantidadAgregada { get; set; }
        public DateTime FechaIngreso { get; set; }
        public string UsuarioNombre { get; set; } = string.Empty;
    }
}
