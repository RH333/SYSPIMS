using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace Barcode.Controllers
{
    public class ReportesController : ControladorBase
    {
        private readonly BarcodeContext _context;

        /// <summary>Reportes admitidos por la exportación a Excel.</summary>
        private static readonly string[] ReportesValidos =
            { "ingresos", "ventas", "posiciones", "productos" };

        public ReportesController(BarcodeContext context)
        {
            _context = context;
        }

        // ------------------------------------------------------------------ vistas

        public async Task<IActionResult> Ingresos() => View(await ObtenerIngresosAsync());

        public async Task<IActionResult> Ventas()
        {
            var reporte = await ObtenerVentasAsync();
            ViewBag.SaldoTotal = reporte.Sum(r => r.TotalGanado);
            return View(reporte);
        }

        public async Task<IActionResult> Posiciones() => View(await ObtenerPosicionesAsync());

        public async Task<IActionResult> Productos() => View(await ObtenerProductosAsync());

        // ------------------------------------------------------------------ consultas
        // Cada reporte resuelve sus nombres con un diccionario cargado en una sola consulta.
        // Antes se ejecutaba una subconsulta por fila para el producto y otra para el usuario.

        private async Task<Dictionary<int, string>> NombresDeUsuarioAsync() =>
            await _context.Usuarios.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Nombre);

        private async Task<Dictionary<string, string>> NombresDeProductoAsync() =>
            await _context.Productos.AsNoTracking()
                .ToDictionaryAsync(p => p.CodigoProducto, p => p.Nombre);

        private async Task<List<IngresoReporteViewModel>> ObtenerIngresosAsync()
        {
            // Se agrupa por día y no por marca de tiempo exacta: agrupar por FechaHora
            // completa dejaba cada registro en su propio grupo y la suma no agregaba nada.
            var datos = await _context.Ingresos
                .AsNoTracking()
                .GroupBy(i => new { i.CodigoProducto, i.Nombre, i.UsuarioId, Fecha = i.FechaHora.Date })
                .Select(g => new
                {
                    g.Key.CodigoProducto,
                    g.Key.Nombre,
                    g.Key.UsuarioId,
                    g.Key.Fecha,
                    Cantidad = g.Sum(x => x.Cantidad)
                })
                .OrderByDescending(x => x.Fecha)
                .ToListAsync();

            var usuarios = await NombresDeUsuarioAsync();

            return datos.Select(d => new IngresoReporteViewModel
            {
                CodigoProducto = d.CodigoProducto,
                Nombre = d.Nombre,
                CantidadAgregada = d.Cantidad,
                FechaIngreso = d.Fecha,
                UsuarioNombre = usuarios.TryGetValue(d.UsuarioId, out var n) ? n : "Desconocido"
            }).ToList();
        }

        private async Task<List<VentasReporteViewModel>> ObtenerVentasAsync()
        {
            // La valorización usa el precio guardado en cada egreso, no el precio actual
            // del producto: así el histórico no se reescribe cuando el precio cambia.
            var datos = await _context.Egresos
                .AsNoTracking()
                .GroupBy(e => new { e.CodigoProducto, e.ProductoId, e.UsuarioId })
                .Select(g => new
                {
                    g.Key.CodigoProducto,
                    g.Key.ProductoId,
                    g.Key.UsuarioId,
                    Cantidad = g.Sum(x => x.Cantidad),
                    Total = g.Sum(x => x.PrecioUnitario * x.Cantidad),
                    UltimaFecha = g.Max(x => x.FechaHora)
                })
                .OrderByDescending(x => x.UltimaFecha)
                .ToListAsync();

            var usuarios = await NombresDeUsuarioAsync();
            var productos = await NombresDeProductoAsync();

            return datos.Select(d => new VentasReporteViewModel
            {
                CodigoProducto = d.CodigoProducto,
                Nombre = productos.TryGetValue(d.CodigoProducto, out var p) ? p : "Desconocido",
                CantidadRestada = d.Cantidad,
                Precio = d.Cantidad > 0 ? decimal.Round(d.Total / d.Cantidad, 2) : 0m,
                TotalGanado = d.Total,
                FechaHora = d.UltimaFecha,
                Usuario = usuarios.TryGetValue(d.UsuarioId, out var u) ? u : "Desconocido"
            }).ToList();
        }

        private async Task<List<PosicionesReporteViewModel>> ObtenerPosicionesAsync()
        {
            // Cada movimiento es una fila: agruparlo por todos sus campos, como se hacía
            // antes, no agregaba nada y solo escondía la intención.
            var datos = await _context.Posiciones
                .AsNoTracking()
                .OrderByDescending(p => p.FechaHora)
                .Select(p => new
                {
                    p.CodigoProducto,
                    p.RendijaOrigen,
                    p.RendijaDestino,
                    p.FechaHora,
                    p.UsuarioId
                })
                .ToListAsync();

            var usuarios = await NombresDeUsuarioAsync();
            var productos = await NombresDeProductoAsync();

            return datos.Select(d => new PosicionesReporteViewModel
            {
                CodigoProducto = d.CodigoProducto,
                Nombre = productos.TryGetValue(d.CodigoProducto, out var p) ? p : "Desconocido",
                RendijaOrigen = d.RendijaOrigen,
                Rendija = d.RendijaDestino,
                FechaHora = d.FechaHora,
                Usuario = usuarios.TryGetValue(d.UsuarioId, out var u) ? u : "Desconocido"
            }).ToList();
        }

        private async Task<List<ProductosReporteViewModel>> ObtenerProductosAsync() =>
            await _context.Productos
                .AsNoTracking()
                .OrderBy(p => p.Nombre)
                .Select(p => new ProductosReporteViewModel
                {
                    CodigoProducto = p.CodigoProducto,
                    Nombre = p.Nombre,
                    Stock = p.StockActual,
                    Precio = p.Precio,
                    Rendija = p.Rendija ?? "Sin asignar"
                })
                .ToListAsync();

        // ------------------------------------------------------------------ exportación

        [HttpGet]
        public async Task<IActionResult> ExportToExcel(string? reportType)
        {
            var tipo = reportType?.Trim().ToLowerInvariant();

            // Antes un reportType nulo provocaba una excepción de referencia nula y
            // cualquier texto se usaba como nombre de hoja de cálculo.
            if (string.IsNullOrEmpty(tipo) || !ReportesValidos.Contains(tipo))
            {
                return BadRequest("Tipo de reporte no válido.");
            }

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            using var paquete = new ExcelPackage();
            var hoja = paquete.Workbook.Worksheets.Add(char.ToUpper(tipo[0]) + tipo[1..]);

            switch (tipo)
            {
                case "ingresos":
                    await EscribirIngresosAsync(hoja);
                    break;
                case "ventas":
                    await EscribirVentasAsync(hoja);
                    break;
                case "posiciones":
                    await EscribirPosicionesAsync(hoja);
                    break;
                default:
                    await EscribirProductosAsync(hoja);
                    break;
            }

            if (hoja.Dimension is not null)
            {
                using var cabecera = hoja.Cells[1, 1, 1, hoja.Dimension.End.Column];
                cabecera.Style.Font.Bold = true;
                hoja.Cells[hoja.Dimension.Address].AutoFitColumns();
            }

            var nombreArchivo = $"{tipo}_Reporte_{DateTime.Now:yyyyMMddHHmmss}.xlsx";
            return File(paquete.GetAsByteArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        nombreArchivo);
        }

        private async Task EscribirIngresosAsync(ExcelWorksheet hoja)
        {
            var datos = await ObtenerIngresosAsync();
            hoja.Cells[1, 1].LoadFromArrays(new List<object[]>
                { new object[] { "Código", "Producto", "Cantidad", "Fecha", "Usuario" } });

            for (var i = 0; i < datos.Count; i++)
            {
                var fila = i + 2;
                hoja.Cells[fila, 1].Value = datos[i].CodigoProducto;
                hoja.Cells[fila, 2].Value = datos[i].Nombre;
                hoja.Cells[fila, 3].Value = datos[i].CantidadAgregada;
                hoja.Cells[fila, 4].Value = datos[i].FechaIngreso;
                hoja.Cells[fila, 4].Style.Numberformat.Format = "yyyy-MM-dd";
                hoja.Cells[fila, 5].Value = datos[i].UsuarioNombre;
            }
        }

        private async Task EscribirVentasAsync(ExcelWorksheet hoja)
        {
            var datos = await ObtenerVentasAsync();
            hoja.Cells[1, 1].LoadFromArrays(new List<object[]>
            {
                new object[] { "Código", "Producto", "Cantidad", "Precio unitario",
                               "Última salida", "Usuario", "Total" }
            });

            for (var i = 0; i < datos.Count; i++)
            {
                var fila = i + 2;
                hoja.Cells[fila, 1].Value = datos[i].CodigoProducto;
                hoja.Cells[fila, 2].Value = datos[i].Nombre;
                hoja.Cells[fila, 3].Value = datos[i].CantidadRestada;
                hoja.Cells[fila, 4].Value = datos[i].Precio;
                hoja.Cells[fila, 4].Style.Numberformat.Format = "#,##0.00";
                hoja.Cells[fila, 5].Value = datos[i].FechaHora;
                hoja.Cells[fila, 5].Style.Numberformat.Format = "yyyy-MM-dd HH:mm:ss";
                hoja.Cells[fila, 6].Value = datos[i].Usuario;
                hoja.Cells[fila, 7].Value = datos[i].TotalGanado;
                hoja.Cells[fila, 7].Style.Numberformat.Format = "#,##0.00";
            }

            var total = datos.Count + 2;
            hoja.Cells[total, 1].Value = "Saldo total ganado";
            hoja.Cells[total, 1].Style.Font.Bold = true;
            hoja.Cells[total, 7].Value = datos.Sum(d => d.TotalGanado);
            hoja.Cells[total, 7].Style.Font.Bold = true;
            hoja.Cells[total, 7].Style.Numberformat.Format = "#,##0.00";
        }

        private async Task EscribirPosicionesAsync(ExcelWorksheet hoja)
        {
            var datos = await ObtenerPosicionesAsync();
            hoja.Cells[1, 1].LoadFromArrays(new List<object[]>
            {
                new object[] { "Código", "Producto", "Rendija origen", "Rendija destino",
                               "Fecha", "Usuario" }
            });

            for (var i = 0; i < datos.Count; i++)
            {
                var fila = i + 2;
                hoja.Cells[fila, 1].Value = datos[i].CodigoProducto;
                hoja.Cells[fila, 2].Value = datos[i].Nombre;
                hoja.Cells[fila, 3].Value = datos[i].RendijaOrigen;
                hoja.Cells[fila, 4].Value = datos[i].Rendija;
                hoja.Cells[fila, 5].Value = datos[i].FechaHora;
                hoja.Cells[fila, 5].Style.Numberformat.Format = "yyyy-MM-dd HH:mm:ss";
                hoja.Cells[fila, 6].Value = datos[i].Usuario;
            }
        }

        private async Task EscribirProductosAsync(ExcelWorksheet hoja)
        {
            var datos = await ObtenerProductosAsync();
            hoja.Cells[1, 1].LoadFromArrays(new List<object[]>
                { new object[] { "Código", "Producto", "Stock", "Precio", "Rendija" } });

            for (var i = 0; i < datos.Count; i++)
            {
                var fila = i + 2;
                hoja.Cells[fila, 1].Value = datos[i].CodigoProducto;
                hoja.Cells[fila, 2].Value = datos[i].Nombre;
                hoja.Cells[fila, 3].Value = datos[i].Stock;
                hoja.Cells[fila, 4].Value = datos[i].Precio;
                hoja.Cells[fila, 4].Style.Numberformat.Format = "#,##0.00";
                hoja.Cells[fila, 5].Value = datos[i].Rendija;
            }
        }
    }
}
