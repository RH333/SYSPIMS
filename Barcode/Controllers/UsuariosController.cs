using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Controllers
{
    [Authorize(Roles = Roles.Administrator)]
    public class UsuariosController : ControladorBase
    {
        private readonly BarcodeContext _context;
        private readonly IPasswordHasher<Usuario> _hasher;

        public UsuariosController(BarcodeContext context, IPasswordHasher<Usuario> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            ViewBag.Categorias = Roles.Todos;
            return View(await _context.Usuarios.AsNoTracking().OrderBy(u => u.Nombre).ToListAsync());
        }

        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.Categorias = Roles.Todos;
            return View(new UsuarioFormViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(UsuarioFormViewModel form)
        {
            ViewBag.Categorias = Roles.Todos;

            if (string.IsNullOrWhiteSpace(form.Password))
            {
                ModelState.AddModelError(nameof(form.Password), "La contraseña es obligatoria.");
            }

            if (!Roles.Todos.Contains(form.Categoria))
            {
                ModelState.AddModelError(nameof(form.Categoria), "La categoría seleccionada no es válida.");
            }

            if (await _context.Usuarios.AnyAsync(u => u.Correo == form.Correo))
            {
                ModelState.AddModelError(nameof(form.Correo), "Ya existe un usuario con ese correo.");
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            var usuario = new Usuario
            {
                Nombre = form.Nombre,
                Correo = form.Correo,
                Categoria = form.Categoria
            };
            usuario.PasswordHash = _hasher.HashPassword(usuario, form.Password!);

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Usuario creado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario is null)
            {
                return NotFound();
            }

            ViewBag.Categorias = Roles.Todos;
            return View(UsuarioFormViewModel.DesdeUsuario(usuario));
        }

        // Antes existían dos acciones Edit marcadas con [HttpPost], lo que producía una
        // AmbiguousMatchException al guardar. Ahora hay una sola.
        [HttpPost]
        public async Task<IActionResult> Edit(int id, UsuarioFormViewModel form)
        {
            ViewBag.Categorias = Roles.Todos;

            if (id != form.Id)
            {
                return BadRequest();
            }

            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario is null)
            {
                return NotFound();
            }

            if (!Roles.Todos.Contains(form.Categoria))
            {
                ModelState.AddModelError(nameof(form.Categoria), "La categoría seleccionada no es válida.");
            }

            if (await _context.Usuarios.AnyAsync(u => u.Correo == form.Correo && u.Id != id))
            {
                ModelState.AddModelError(nameof(form.Correo), "Ya existe otro usuario con ese correo.");
            }

            // Impide que se quede sin administradores al degradar al último que queda.
            if (usuario.Categoria == Roles.Administrator && form.Categoria != Roles.Administrator
                && await EsUltimoAdministradorAsync(id))
            {
                ModelState.AddModelError(nameof(form.Categoria),
                    "No se puede cambiar la categoría del último usuario Administrator.");
            }

            if (!ModelState.IsValid)
            {
                return View(form);
            }

            usuario.Nombre = form.Nombre;
            usuario.Correo = form.Correo;
            usuario.Categoria = form.Categoria;

            // La contraseña solo se cambia si se escribió una nueva.
            if (!string.IsNullOrWhiteSpace(form.Password))
            {
                usuario.PasswordHash = _hasher.HashPassword(usuario, form.Password);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var usuario = await _context.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (usuario is null)
            {
                ViewBag.ErrorMessage = "El usuario solicitado no existe.";
                return View("Error");
            }

            if (usuario.Categoria == Roles.Administrator && await EsUltimoAdministradorAsync(id))
            {
                ViewBag.ErrorMessage = "No se puede eliminar el último usuario con categoría 'Administrator'.";
                return View("Error");
            }

            return View(usuario);
        }

        [HttpPost, ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var usuario = await _context.Usuarios.FindAsync(id);
            if (usuario is null)
            {
                return RedirectToAction(nameof(Index));
            }

            // La validación se repite en el POST: la del GET solo oculta el formulario.
            if (usuario.Categoria == Roles.Administrator && await EsUltimoAdministradorAsync(id))
            {
                ViewBag.ErrorMessage = "No se puede eliminar el último usuario con categoría 'Administrator'.";
                return View("Error");
            }

            if (usuario.Id == UsuarioActualId)
            {
                ViewBag.ErrorMessage = "No puede eliminar su propio usuario mientras tiene la sesión iniciada.";
                return View("Error");
            }

            // Los movimientos conservan la referencia al usuario (DeleteBehavior.Restrict),
            // por lo que se informa en lugar de romper la integridad del histórico.
            var tieneMovimientos =
                await _context.Ingresos.AnyAsync(i => i.UsuarioId == id) ||
                await _context.Egresos.AnyAsync(e => e.UsuarioId == id) ||
                await _context.Posiciones.AnyAsync(p => p.UsuarioId == id);

            if (tieneMovimientos)
            {
                ViewBag.ErrorMessage =
                    "No se puede eliminar el usuario porque tiene movimientos registrados. " +
                    "Cambie su categoría o solicite su desactivación para conservar la trazabilidad.";
                return View("Error");
            }

            _context.Usuarios.Remove(usuario);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Usuario eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> EsUltimoAdministradorAsync(int idExcluido) =>
            !await _context.Usuarios.AnyAsync(u => u.Categoria == Roles.Administrator && u.Id != idExcluido);
    }
}
