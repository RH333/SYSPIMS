using System.ComponentModel.DataAnnotations;

namespace Barcode.Models
{
    /// <summary>
    /// Datos que viajan desde el formulario de usuarios. La contraseña se recibe en claro
    /// únicamente aquí y se cifra antes de persistirla; nunca se devuelve a la vista.
    /// </summary>
    public class UsuarioFormViewModel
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
        /// Obligatoria al crear. Al editar, dejarla vacía conserva la contraseña actual.
        /// </summary>
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "La contraseña debe tener al menos 8 caracteres.")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "La categoría es obligatoria.")]
        public string Categoria { get; set; } = Roles.Operario;

        public static UsuarioFormViewModel DesdeUsuario(Usuario u) => new()
        {
            Id = u.Id,
            Nombre = u.Nombre,
            Correo = u.Correo,
            Categoria = u.Categoria
        };
    }
}
