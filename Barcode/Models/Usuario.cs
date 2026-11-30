using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(255)]
        public string Nombre { get; set; } = string.Empty;

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
        [StringLength(255)]
        public string Correo { get; set; } = string.Empty;

        /// <summary>
        /// Contraseña cifrada con <see cref="Microsoft.AspNetCore.Identity.PasswordHasher{TUser}"/>.
        /// Nunca se expone en vistas ni se recibe desde el formulario.
        /// </summary>
        [Required]
        [StringLength(255)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required(ErrorMessage = "La categoría es obligatoria.")]
        [StringLength(50)]
        public string Categoria { get; set; } = Roles.Operario;

        public bool EsAdministrador => Categoria == Roles.Administrator;
    }
}
