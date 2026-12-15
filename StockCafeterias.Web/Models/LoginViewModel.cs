using System.ComponentModel.DataAnnotations;

namespace StockCafeterias.Web.Models;

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Ingrese el usuario.")]
    [StringLength(50)]
    [Display(Name = "Usuario")]
    public string NombreUsuario { get; set; } = "";

    [Required(ErrorMessage = "Ingrese la contraseña.")]
    [StringLength(128)]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string Contrasena { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
