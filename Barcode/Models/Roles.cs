namespace Barcode.Models
{
    /// <summary>
    /// Perfiles de usuario del sistema. Coinciden con el valor de <see cref="Usuario.Categoria"/>
    /// y con el claim de rol que se emite al iniciar sesión.
    /// </summary>
    public static class Roles
    {
        public const string Administrator = "Administrator";
        public const string Operario = "Operario";

        public static readonly string[] Todos = { Administrator, Operario };
    }
}
