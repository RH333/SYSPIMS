using System.Security.Claims;
using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Controllers
{
    [AllowAnonymous]
    public class LoginController : Controller
    {
        private readonly BarcodeContext _context;
        private readonly IPasswordHasher<Usuario> _hasher;
        private readonly ILogger<LoginController> _logger;

        public LoginController(BarcodeContext context, IPasswordHasher<Usuario> hasher,
                               ILogger<LoginController> logger)
        {
            _context = context;
            _hasher = hasher;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Welcome", "Home");
            }

            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Index(string? username, string? password, string? returnUrl)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ErrorMessage = "Ingrese su correo y su contraseña.";
                return View();
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Correo == username);

            if (usuario is null || !await ContraseñaValidaAsync(usuario, password))
            {
                // Mensaje único: no se revela si falló el usuario o la contraseña.
                _logger.LogWarning("Intento de inicio de sesión fallido para {Usuario}", username);
                ViewBag.ErrorMessage = "Usuario o contraseña incorrectos.";
                return View();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new(ClaimTypes.Name, usuario.Correo),
                new(ClaimTypes.GivenName, usuario.Nombre),
                new(ClaimTypes.Role, usuario.Categoria)
            };

            var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                                          new ClaimsPrincipal(identidad));

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Welcome", "Home");
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Index));
        }

        /// <summary>
        /// Verifica la contraseña contra el hash almacenado.
        /// Compatibilidad temporal: si el registro todavía guarda la contraseña en claro
        /// (esquema anterior a la migración), se compara en claro una única vez y se
        /// reemplaza por su hash. Este bloque puede eliminarse cuando todos los usuarios
        /// hayan iniciado sesión al menos una vez.
        /// </summary>
        private async Task<bool> ContraseñaValidaAsync(Usuario usuario, string password)
        {
            const string PrefijoHashIdentity = "AQAAAA";

            if (usuario.PasswordHash.StartsWith(PrefijoHashIdentity, StringComparison.Ordinal))
            {
                var resultado = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password);

                if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
                {
                    usuario.PasswordHash = _hasher.HashPassword(usuario, password);
                    await _context.SaveChangesAsync();
                    return true;
                }

                return resultado == PasswordVerificationResult.Success;
            }

            if (!string.Equals(usuario.PasswordHash, password, StringComparison.Ordinal))
            {
                return false;
            }

            _logger.LogInformation("Migrando a hash la contraseña del usuario {Id}", usuario.Id);
            usuario.PasswordHash = _hasher.HashPassword(usuario, password);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
