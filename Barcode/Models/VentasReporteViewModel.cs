namespace Barcode.Models
{
    public class VentasReporteViewModel
    {
        public string CodigoProducto { get; set; } = string.Empty;
        public string Nombre { get; set; } = string.Empty;
        public int CantidadRestada { get; set; }

        /// <summary>Precio unitario promedio ponderado de las salidas agrupadas.</summary>
        public decimal Precio { get; set; }

        public DateTime FechaHora { get; set; }
        public string Usuario { get; set; } = string.Empty;

        /// <summary>Suma de PrecioUnitario x Cantidad de cada salida incluida en el grupo.</summary>
        public decimal TotalGanado { get; set; }
    }
}
