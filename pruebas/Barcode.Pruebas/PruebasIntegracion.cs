using System.Security.Claims;
using Barcode.Controllers;
using Barcode.Data;
using Barcode.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Barcode.Pruebas;

/// <summary>
/// Pruebas de integración: ejercitan el controlador junto con Entity Framework Core y un
/// motor relacional real (SQLite en memoria), de modo que se comprueban la transacción,
/// la actualización del stock y el mapeo de las entidades, y no solo la lógica aislada.
/// </summary>
public class PruebasIntegracion : IDisposable
{
    private readonly SqliteConnection _conexion;
    private readonly DbContextOptions<BarcodeContext> _opciones;

    public PruebasIntegracion()
    {
        _conexion = new SqliteConnection("DataSource=:memory:");
        _conexion.Open();
        _opciones = new DbContextOptionsBuilder<BarcodeContext>().UseSqlite(_conexion).Options;

        using var contexto = new BarcodeContext(_opciones);
        contexto.Database.EnsureCreated();
        contexto.Usuarios.Add(new Usuario
        {
            Id = 1,
            Nombre = "Operario de prueba",
            Correo = "operario@prosemedic.com",
            PasswordHash = "hash-de-prueba",
            Categoria = Roles.Operario
        });
        contexto.Productos.Add(new Producto
        {
            Id = 1,
            CodigoProducto = "123456789",
            Nombre = "Guantes de Nitrilo para examen Cranberry",
            Descripcion = "Guantes polvoreados y esterilizados",
            Precio = 20m,
            StockActual = 100,
            Rendija = "C"
        });
        contexto.SaveChanges();
    }

    public void Dispose() => _conexion.Dispose();

    private static IngresosController ControladorAutenticado(BarcodeContext contexto, int usuarioId = 1)
    {
        var identidad = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuarioId.ToString()),
            new Claim(ClaimTypes.GivenName, "Operario de prueba"),
            new Claim(ClaimTypes.Role, Roles.Operario)
        }, "Cookies");

        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identidad) };
        return new IngresosController(contexto)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new TempDataDeMemoria())
        };
    }

    [Fact(DisplayName = "PI01 Un ingreso válido suma al stock y queda registrado con su responsable")]
    public async Task IngresoValidoActualizaStock()
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = await controlador.Create("123456789", null, null, 20m, 15, "B");

        var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Create", redireccion.ActionName);

        using var verificacion = new BarcodeContext(_opciones);
        var producto = await verificacion.Productos.SingleAsync(p => p.CodigoProducto == "123456789");
        Assert.Equal(115, producto.StockActual);
        Assert.Equal("B", producto.Rendija);

        var ingreso = await verificacion.Ingresos.SingleAsync();
        Assert.Equal(15, ingreso.Cantidad);
        Assert.Equal(1, ingreso.UsuarioId);
        Assert.NotEqual(default, ingreso.FechaHora);
    }

    [Fact(DisplayName = "PI02 Un código no registrado se da de alta dentro del mismo flujo")]
    public async Task ProductoNuevoSeCreaConElIngreso()
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = await controlador.Create("7751234567895", "Mascarilla quirúrgica",
                                                 "Caja por 50 unidades", 35m, 10, "A");

        Assert.IsType<RedirectToActionResult>(resultado);

        using var verificacion = new BarcodeContext(_opciones);
        var creado = await verificacion.Productos.SingleAsync(p => p.CodigoProducto == "7751234567895");
        Assert.Equal("Mascarilla quirúrgica", creado.Nombre);
        Assert.Equal(10, creado.StockActual);
        Assert.Equal(2, await verificacion.Productos.CountAsync());
    }

    [Theory(DisplayName = "PI03 El servidor rechaza los datos inválidos sin grabar nada")]
    [InlineData("", 10, 20)]
    [InlineData("123456789", 0, 20)]
    [InlineData("123456789", -5, 20)]
    [InlineData("123456789", 10, 0)]
    public async Task DatosInvalidosNoSeGraban(string codigo, int cantidad, decimal precio)
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = await controlador.Create(codigo, "Nombre", "Descripción", precio, cantidad, "B");

        Assert.IsType<ViewResult>(resultado);
        Assert.NotNull(controlador.ViewBag.ErrorMessage);

        using var verificacion = new BarcodeContext(_opciones);
        Assert.Empty(verificacion.Ingresos);
        var producto = await verificacion.Productos.SingleAsync(p => p.CodigoProducto == "123456789");
        Assert.Equal(100, producto.StockActual);
    }

    [Fact(DisplayName = "PI04 Un producto sin nombre no puede darse de alta")]
    public async Task ProductoNuevoExigeNombre()
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = await controlador.Create("999888777", null, null, 10m, 5, "A");

        Assert.IsType<ViewResult>(resultado);

        using var verificacion = new BarcodeContext(_opciones);
        Assert.Equal(1, await verificacion.Productos.CountAsync());
        Assert.Empty(verificacion.Ingresos);
    }

    [Fact(DisplayName = "PI05 La consulta por código devuelve los datos del producto")]
    public async Task ConsultaDevuelveElProducto()
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = Assert.IsType<JsonResult>(await controlador.BuscarProducto(" 123456789 "));

        Assert.NotNull(resultado.Value);
        var datos = resultado.Value!.GetType();
        Assert.Equal("Guantes de Nitrilo para examen Cranberry",
                     datos.GetProperty("nombre")!.GetValue(resultado.Value));
        Assert.Equal(100, datos.GetProperty("stockActual")!.GetValue(resultado.Value));
        Assert.Equal("C", datos.GetProperty("rendija")!.GetValue(resultado.Value));
    }

    [Fact(DisplayName = "PI06 La consulta de un código inexistente no devuelve datos")]
    public async Task ConsultaDeCodigoInexistente()
    {
        using var contexto = new BarcodeContext(_opciones);
        var controlador = ControladorAutenticado(contexto);

        var resultado = Assert.IsType<JsonResult>(await controlador.BuscarProducto("000000000"));

        Assert.Null(resultado.Value);
    }

    [Fact(DisplayName = "PI07 Sin sesión válida el ingreso no se registra")]
    public async Task SinSesionNoSeRegistra()
    {
        using var contexto = new BarcodeContext(_opciones);
        var httpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity()) };
        var controlador = new IngresosController(contexto)
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext },
            TempData = new TempDataDictionary(httpContext, new TempDataDeMemoria())
        };

        var resultado = await controlador.Create("123456789", null, null, 20m, 5, "B");

        var redireccion = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Login", redireccion.ControllerName);

        using var verificacion = new BarcodeContext(_opciones);
        Assert.Empty(verificacion.Ingresos);
    }

    [Fact(DisplayName = "PI08 El historial conserva el precio del momento aunque cambie el del producto")]
    public async Task HistorialNoSeReescribe()
    {
        using (var contexto = new BarcodeContext(_opciones))
        {
            var controlador = ControladorAutenticado(contexto);
            await controlador.Create("123456789", null, null, 20m, 5, "C");
        }

        using (var cambio = new BarcodeContext(_opciones))
        {
            var producto = await cambio.Productos.SingleAsync(p => p.CodigoProducto == "123456789");
            producto.Precio = 45m;
            await cambio.SaveChangesAsync();
        }

        using var verificacion = new BarcodeContext(_opciones);
        var ingreso = await verificacion.Ingresos.SingleAsync();
        Assert.Equal(20m, ingreso.Precio);
    }

    /// <summary>Proveedor mínimo de TempData: las pruebas no usan sesión ni cookies.</summary>
    private sealed class TempDataDeMemoria : ITempDataProvider
    {
        private IDictionary<string, object?> _valores = new Dictionary<string, object?>();

        public IDictionary<string, object?> LoadTempData(HttpContext context) => _valores;

        public void SaveTempData(HttpContext context, IDictionary<string, object?> values) => _valores = values;
    }
}
