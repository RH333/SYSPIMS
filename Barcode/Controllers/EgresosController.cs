using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Controllers
{
    public class EgresosController : ControladorBase
    {
        private readonly BarcodeContext _context;

        public EgresosController(BarcodeContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create(string? codigoProducto, int cantidad)
        {
            codigoProducto = codigoProducto?.Trim();

            if (string.IsNullOrWhiteSpace(codigoProducto))
            {
                ViewBag.ErrorMessage = "El código de producto es obligatorio.";
                return View();
            }

            if (cantidad <= 0)
            {
                ViewBag.ErrorMessage = "La cantidad debe ser mayor a cero.";
                return View();
            }

            var usuarioId = UsuarioActualId;
            if (usuarioId is null)
            {
                return RedirectToAction("Index", "Login");
            }

            var producto = await _context.Productos
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.CodigoProducto == codigoProducto);

            if (producto is null)
            {
                ViewBag.ErrorMessage = "Producto no encontrado.";
                return View();
            }

            await using var transaccion = await _context.Database.BeginTransactionAsync();

            // El descuento se hace condicionado al stock disponible en la misma sentencia:
            // si otra operación consumió las unidades entre la lectura y la escritura,
            // no se actualiza ninguna fila y la salida se rechaza.
            var filasAfectadas = await _context.Productos
                .Where(p => p.Id == producto.Id && p.StockActual >= cantidad)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.StockActual, p => p.StockActual - cantidad));

            if (filasAfectadas == 0)
            {
                await transaccion.RollbackAsync();
                ViewBag.ErrorMessage = "No hay suficiente stock disponible para completar el egreso.";
                return View();
            }

            _context.Egresos.Add(new Egreso
            {
                CodigoProducto = producto.CodigoProducto,
                ProductoId = producto.Id,
                Cantidad = cantidad,
                // Se guarda el precio vigente: el reporte de ventas no debe reescribirse
                // si el precio del producto cambia más adelante.
                PrecioUnitario = producto.Precio,
                FechaHora = DateTime.Now,
                UsuarioId = usuarioId.Value
            });
            await _context.SaveChangesAsync();

            await transaccion.CommitAsync();

            TempData["SuccessMessage"] = "Egreso registrado exitosamente.";
            return RedirectToAction(nameof(Create));
        }

        [HttpGet]
        public async Task<IActionResult> BuscarProducto(string? codigoProducto)
        {
            if (string.IsNullOrWhiteSpace(codigoProducto))
            {
                return Json(null);
            }

            var producto = await _context.Productos
                .AsNoTracking()
                .Where(p => p.CodigoProducto == codigoProducto.Trim())
                .Select(p => new
                {
                    nombre = p.Nombre,
                    descripcion = p.Descripcion,
                    precio = p.Precio,
                    stockActual = p.StockActual,
                    rendija = p.Rendija
                })
                .FirstOrDefaultAsync();

            return Json(producto);
        }
    }
}
