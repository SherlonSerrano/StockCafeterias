using System.ComponentModel.DataAnnotations;

namespace StockCafeterias.Web.Models;

public class CierreFormViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Seleccione una cafetería.")]
    public int IdLocal { get; set; }
    [StringLength(200, ErrorMessage = "La observación admite hasta 200 caracteres.")]
    public string? Observacion { get; set; }
    public List<CierreDetalleViewModel> Detalles { get; set; } = new();
}

public class CierreDetalleViewModel
{
    public int IdInsumo { get; set; }
    public string? Descripcion { get; set; }
    public string? Unidad { get; set; }
    public decimal CantidadEsperada { get; set; }
    [Required(ErrorMessage = "Ingrese el conteo físico.")]
    [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Cantidad fuera de rango.")]
    public decimal? CantidadFinal { get; set; }
}
