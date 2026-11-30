using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    public class Egreso
    {
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string CodigoProducto { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a cero.")]
        public int Cantidad { get; set; }

        public DateTime FechaHora { get; set; }

        /// <summary>
        /// Precio unitario vigente al momento de la salida. Se almacena para que el reporte
        /// de ventas refleje lo realmente valorizado y no se reescriba si cambia el precio
        /// del producto.
        /// </summary>
        public decimal PrecioUnitario { get; set; }

        public decimal Total => PrecioUnitario * Cantidad;

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }

        public int ProductoId { get; set; }
        public Producto? Producto { get; set; }
    }
}
