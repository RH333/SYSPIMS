using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    public class Posicion
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El código de producto es obligatorio.")]
        [StringLength(255)]
        public string CodigoProducto { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string RendijaOrigen { get; set; } = string.Empty;

        public DateTime FechaHora { get; set; }

        [Required(ErrorMessage = "La rendija de destino es obligatoria.")]
        [StringLength(50)]
        public string RendijaDestino { get; set; } = string.Empty;

        public int UsuarioId { get; set; }
        public Usuario? Usuario { get; set; }
    }
}
