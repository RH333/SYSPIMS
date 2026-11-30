using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    public class Producto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El código de producto es obligatorio.")]
        [StringLength(255)]
        public string CodigoProducto { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(255)]
        public string Nombre { get; set; } = string.Empty;

        public string? Descripcion { get; set; }

        [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor a cero.")]
        public decimal Precio { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock actual debe ser un número positivo.")]
        public int StockActual { get; set; }

        /// <summary>
        /// Ubicación física actual del producto. Antes se deducía del último ingreso, lo que
        /// obligaba a mutar el histórico; ahora es un dato propio del producto.
        /// </summary>
        [StringLength(50)]
        public string? Rendija { get; set; }
    }
}
