using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Controllers
{
    public class IngresosController : ControladorBase
    {
        private readonly BarcodeContext _context;

        public IngresosController(BarcodeContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create(string? codigoProducto, string? nombre,
                                                string? descripcion, decimal precio,
                                                int cantidad, string? rendija)
        {
            codigoProducto = codigoProducto?.Trim();
            nombre = nombre?.Trim();
            rendija = rendija?.Trim();

            if (string.IsNullOrWhiteSpace(codigoProducto))
            {
                return Rechazar("codigoProducto", "El código de producto es obligatorio.");
            }

            // Un valor no numérico llega como 0 por el enlace de modelo, así que también
            // se rechaza aquí sin producir un error de servidor.
            if (cantidad <= 0)
            {
                return Rechazar("Cantidad", "La cantidad debe ser un número entero mayor a cero.");
            }

            if (precio <= 0)
            {
                return Rechazar("Precio", "El precio debe ser mayor a cero.");
            }

            var usuarioId = UsuarioActualId;
            if (usuarioId is null)
            {
                // La cookie es válida pero no trae identificador: se fuerza un nuevo inicio de sesión.
                return RedirectToAction("Index", "Login");
            }

            await using var transaccion = await _context.Database.BeginTransactionAsync();

            var producto = await _context.Productos
                .FirstOrDefaultAsync(p => p.CodigoProducto == codigoProducto);

            if (producto is null)
            {
                if (string.IsNullOrWhiteSpace(nombre))
                {
                    return Rechazar("Nombre",
                        "El producto no existe: indique el nombre para darlo de alta.");
                }

                producto = new Producto
                {
                    CodigoProducto = codigoProducto,
                    Nombre = nombre,
                    Descripcion = descripcion,
                    Precio = precio,
                    StockActual = 0,
                    Rendija = rendija
                };
                _context.Productos.Add(producto);
                await _context.SaveChangesAsync();
            }

            _context.Ingresos.Add(new Ingreso
            {
                CodigoProducto = producto.CodigoProducto,
                Nombre = producto.Nombre,
                Descripcion = descripcion ?? producto.Descripcion,
                Precio = precio,
                Cantidad = cantidad,
                RendijaDestino = rendija,
                FechaHora = DateTime.Now,
                UsuarioId = usuarioId.Value
            });
            await _context.SaveChangesAsync();

            // El stock se actualiza con una sentencia atómica en la base de datos.
            // Leerlo, sumarle y volver a guardarlo perdía operaciones simultáneas.
            await _context.Productos
                .Where(p => p.Id == producto.Id)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(p => p.StockActual, p => p.StockActual + cantidad)
                    .SetProperty(p => p.Rendija, p => rendija ?? p.Rendija));

            await transaccion.CommitAsync();

            TempData["SuccessMessage"] = "Ingreso registrado correctamente.";
            return RedirectToAction(nameof(Create));
        }

        /// <summary>
        /// Consulta el maestro de productos al leer un código (HU04). Devuelve null si el
        /// código no existe, en cuyo caso la vista ofrece darlo de alta en el mismo formulario.
        /// </summary>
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

        /// <summary>
        /// Devuelve el formulario con el mensaje de error asociado al campo que lo provocó.
        /// La vista vuelve a mostrar lo que el usuario ya había escrito.
        /// </summary>
        private IActionResult Rechazar(string campo, string mensaje)
        {
            ViewBag.ErrorMessage = mensaje;
            ViewBag.CampoInvalido = campo;
            return View();
        }
    }
}
