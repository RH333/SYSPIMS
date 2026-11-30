using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    public class Ingreso
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El código de producto es obligatorio.")]
        [StringLength(255)]
        public string CodigoProducto { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a cero.")]
        public int Cantidad { get; set; }

        public DateTime FechaHora { get; set; }

        [StringLength(50)]
        public string? RendijaDestino { get; set; }

        /// <summary>Nombre del producto al momento del ingreso (registro histórico).</summary>
        [Required]
        [StringLength(255)]
        public string Nombre { get; set; } = string.Empty;

        [StringLength(255)]
        public string? Descripcion { get; set; }

        /// <summary>
        /// Precio unitario al momento del ingreso. Se conserva como dato histórico:
        /// un cambio posterior del precio del producto no debe alterar este registro.
        /// </summary>
        [Range(0.01, double.MaxValue, ErrorMessage = "El precio debe ser mayor a cero.")]
        public decimal Precio { get; set; }

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }
    }
}
