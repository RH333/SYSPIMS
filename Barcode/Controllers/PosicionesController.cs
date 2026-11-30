using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Controllers
{
    public class PosicionesController : ControladorBase
    {
        private readonly BarcodeContext _context;

        public PosicionesController(BarcodeContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpGet]
        public async Task<IActionResult> BuscarProducto(string? codigoProducto)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
            {
                return Json(null);
            }

            // La ubicación actual es un dato del producto. Antes se deducía del último
            // ingreso mediante un join, lo que devolvía una rendija arbitraria cuando el
            // producto tenía varios ingresos.
            var producto = await _context.Productos
                .AsNoTracking()
                .Where(p => p.CodigoProducto == codigoProducto.Trim())
                .Select(p => new
                {
                    nombre = p.Nombre,
                    rendijaOrigen = p.Rendija,
                    stockActual = p.StockActual
                })
                .FirstOrDefaultAsync();

            return Json(producto);
        }

        [HttpPost]
        public async Task<IActionResult> Create(string? codigoProducto, string? rendijaDestino)
        {
            codigoProducto = codigoProducto?.Trim();
            rendijaDestino = rendijaDestino?.Trim();

            if (string.IsNullOrWhiteSpace(codigoProducto) || string.IsNullOrWhiteSpace(rendijaDestino))
            {
                ViewBag.ErrorMessage = "Por favor complete todos los campos.";
                return View();
            }

            var usuarioId = UsuarioActualId;
            if (usuarioId is null)
            {
                return RedirectToAction("Index", "Login");
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.CodigoProducto == codigoProducto);

            if (producto is null)
            {
                ViewBag.ErrorMessage = "Producto no encontrado.";
                return View();
            }

            var rendijaOrigen = producto.Rendija;

            if (string.Equals(rendijaOrigen, rendijaDestino, StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.ErrorMessage = "El producto ya se encuentra en esa rendija.";
                return View();
            }

            await using var transaccion = await _context.Database.BeginTransactionAsync();

            _context.Posiciones.Add(new Posicion
            {
                CodigoProducto = producto.CodigoProducto,
                RendijaOrigen = rendijaOrigen ?? "Sin asignar",
                RendijaDestino = rendijaDestino,
                FechaHora = DateTime.Now,
                UsuarioId = usuarioId.Value
            });

            // Se actualiza la ubicación del producto; el histórico de ingresos queda intacto.
            producto.Rendija = rendijaDestino;

            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();

            TempData["SuccessMessage"] = "Posición registrada y rendija actualizada correctamente.";
            return RedirectToAction(nameof(Create));
        }
    }
}
