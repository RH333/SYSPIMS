using Barcode.Models;
using Microsoft.AspNetCore.Identity;

namespace Barcode.Pruebas;

/// <summary>
/// Pruebas unitarias: ejercitan una pieza aislada del sistema, sin base de datos
/// ni servidor web. Cubren el cifrado de contraseñas (RNF02) y las reglas del
/// modelo de dominio que deciden el perfil del usuario (RF01).
/// </summary>
public class PruebasUnitarias
{
    private readonly PasswordHasher<Usuario> _hasher = new();

    [Fact(DisplayName = "PU01 La contraseña nunca se guarda en texto plano")]
    public void ContrasenaSeCifra()
    {
        var usuario = new Usuario { Correo = "operario@prosemedic.com" };

        var hash = _hasher.HashPassword(usuario, "Clave.Segura2026");

        Assert.NotEqual("Clave.Segura2026", hash);
        Assert.DoesNotContain("Clave.Segura2026", hash);
        Assert.True(hash.Length > 40, "El hash debe tener la longitud propia de PBKDF2.");
    }

    [Fact(DisplayName = "PU02 Dos cifrados de la misma clave producen hashes distintos")]
    public void CadaCifradoUsaSalDistinta()
    {
        var usuario = new Usuario { Correo = "operario@prosemedic.com" };

        var primero = _hasher.HashPassword(usuario, "Clave.Segura2026");
        var segundo = _hasher.HashPassword(usuario, "Clave.Segura2026");

        Assert.NotEqual(primero, segundo);
    }

    [Fact(DisplayName = "PU03 La contraseña correcta se verifica contra su hash")]
    public void ContrasenaCorrectaSeVerifica()
    {
        var usuario = new Usuario { Correo = "operario@prosemedic.com" };
        usuario.PasswordHash = _hasher.HashPassword(usuario, "Clave.Segura2026");

        var resultado = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, "Clave.Segura2026");

        Assert.Equal(PasswordVerificationResult.Success, resultado);
    }

    [Theory(DisplayName = "PU04 Una contraseña equivocada no se verifica")]
    [InlineData("clave.segura2026")]
    [InlineData("Clave.Segura2025")]
    [InlineData("")]
    public void ContrasenaIncorrectaSeRechaza(string intento)
    {
        var usuario = new Usuario { Correo = "operario@prosemedic.com" };
        usuario.PasswordHash = _hasher.HashPassword(usuario, "Clave.Segura2026");

        var resultado = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, intento);

        Assert.Equal(PasswordVerificationResult.Failed, resultado);
    }

    [Fact(DisplayName = "PU05 El perfil Administrator otorga privilegios de administración")]
    public void AdministradorSeReconocePorSuCategoria()
    {
        var administrador = new Usuario { Categoria = Roles.Administrator };
        var operario = new Usuario { Categoria = Roles.Operario };

        Assert.True(administrador.EsAdministrador);
        Assert.False(operario.EsAdministrador);
    }

    [Fact(DisplayName = "PU06 Un usuario nuevo nace con el perfil de menor privilegio")]
    public void PerfilPorOmisionEsOperario()
    {
        var usuario = new Usuario();

        Assert.Equal(Roles.Operario, usuario.Categoria);
        Assert.False(usuario.EsAdministrador);
    }

    [Fact(DisplayName = "PU07 El catálogo de perfiles contiene los dos definidos")]
    public void CatalogoDePerfiles()
    {
        Assert.Equal(2, Roles.Todos.Length);
        Assert.Contains(Roles.Administrator, Roles.Todos);
        Assert.Contains(Roles.Operario, Roles.Todos);
    }

    [Fact(DisplayName = "PU08 El total de un egreso es la cantidad por el precio unitario")]
    public void TotalDelEgreso()
    {
        var egreso = new Egreso { Cantidad = 7, PrecioUnitario = 12.50m };

        Assert.Equal(87.50m, egreso.Total);
    }
}
