using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Barcode.Controllers
{
    /// <summary>
    /// Base de los controladores autenticados. Publica el nombre y la categoría del usuario
    /// en <c>ViewBag</c> a partir de los claims de la cookie.
    /// Antes cada acción repetía una consulta a la base de datos para lo mismo, y esa consulta
    /// devolvía null cuando no había sesión, lo que provocaba errores de referencia nula.
    /// </summary>
    public abstract class ControladorBase : Controller
    {
        /// <summary>Id del usuario autenticado, o null si no hay sesión válida.</summary>
        protected int? UsuarioActualId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        protected string? UsuarioActualNombre => User.FindFirstValue(ClaimTypes.GivenName);

        protected string? UsuarioActualCategoria => User.FindFirstValue(ClaimTypes.Role);

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            ViewBag.Nombre = UsuarioActualNombre;
            ViewBag.Categoria = UsuarioActualCategoria;
            base.OnActionExecuting(context);
        }
    }
}
