using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StockCafeterias.Datos.Contexto;
using StockCafeterias.Negocio.Servicios;
using StockCafeterias.Web.Models;

namespace StockCafeterias.Web.Controllers;

[Authorize(Roles = "1,2")]
public class CierresController : Controller
{
    private readonly StockCafeteriasContext _context;
    public CierresController(StockCafeteriasContext context) => _context = context;
    private int? IdLocalUsuario => int.TryParse(User.FindFirstValue("IdLocal"), out int id) ? id : null;
    private bool PuedeCerrar(int idLocal) => User.IsInRole("1") || (User.IsInRole("2") && IdLocalUsuario == idLocal);

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var query = _context.CierreDia.AsNoTracking().Include(c => c.IdLocalNavigation)
            .Include(c => c.IdUsuarioNavigation).Where(c => c.Estado == 1);
        if (!User.IsInRole("1")) query = query.Where(c => c.IdLocal == IdLocalUsuario);
        return View(await query.OrderByDescending(c => c.FechaCierre).ThenByDescending(c => c.IdCierreDia).Take(50).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Registrar(int idLocal = 0)
    {
        if (!User.IsInRole("1")) idLocal = IdLocalUsuario ?? 0;
        if (idLocal != 0 && !PuedeCerrar(idLocal)) return Forbid();
        var vm = new CierreFormViewModel { IdLocal = idLocal };
        await CargarLocales(vm);
        await CargarDetalles(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(CierreFormViewModel vm)
    {
        if (!PuedeCerrar(vm.IdLocal) || !int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int idUsuario)) return Forbid();
        if (vm.Detalles.Count == 0) ModelState.AddModelError("", "No hay insumos para registrar.");
        if (ModelState.IsValid)
        {
            try
            {
                var conteos = vm.Detalles.Select(d => new ConteoCierre(d.IdInsumo, d.CantidadEsperada, d.CantidadFinal!.Value)).ToList();
                int id = await new CierreDiaServicio(_context).RegistrarAsync(vm.IdLocal, idUsuario, vm.Observacion, conteos);
                TempData["MensajeExito"] = "Cierre diario registrado correctamente con todos sus detalles.";
                return RedirectToAction(nameof(Detalle), new { id });
            }
            catch (InvalidOperationException ex) { ModelState.AddModelError("", ex.Message); }
            catch (DbUpdateException) { ModelState.AddModelError("", "No se pudo guardar el cierre. No se confirmó ningún detalle."); }
            catch (Microsoft.Data.SqlClient.SqlException) { ModelState.AddModelError("", "No se pudo confirmar el cierre. Consulte el historial antes de reintentar."); }
        }
        // Restore descriptions from the database, not from the browser.
        await CargarLocales(vm);
        var originales = vm.Detalles;
        await CargarDetalles(vm);
        var validos = originales.GroupBy(d => d.IdInsumo).ToDictionary(g => g.Key, g => g.First());
        bool coincide = vm.Detalles.Count == originales.Count && vm.Detalles.All(d => validos.ContainsKey(d.IdInsumo));
        if (coincide)
        {
            foreach (var d in vm.Detalles) d.CantidadFinal = validos[d.IdInsumo].CantidadFinal;
        }
        // Remove old indexed values; their ordering/expected amounts may be stale.
        foreach (var clave in ModelState.Keys.Where(k => k.StartsWith("Detalles[", StringComparison.Ordinal)).ToList())
        {
            foreach (var error in ModelState[clave]!.Errors) ModelState.AddModelError("", string.IsNullOrWhiteSpace(error.ErrorMessage) ? "Revise los conteos físicos." : error.ErrorMessage);
            ModelState.Remove(clave);
        }
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var cierre = await _context.CierreDia.AsNoTracking().Include(c => c.IdLocalNavigation)
            .Include(c => c.IdUsuarioNavigation).Include(c => c.DetalleCierre).ThenInclude(d => d.IdInsumoNavigation)
            .SingleOrDefaultAsync(c => c.IdCierreDia == id && c.Estado == 1);
        if (cierre == null) return NotFound();
        if (!PuedeCerrar(cierre.IdLocal)) return Forbid();
        return View(cierre);
    }

    private async Task CargarLocales(CierreFormViewModel vm)
    {
        var query = _context.Local.AsNoTracking().Where(l => l.Estado == 1);
        if (!User.IsInRole("1")) query = query.Where(l => l.IdLocal == IdLocalUsuario);
        ViewBag.Locales = new SelectList(await query.OrderBy(l => l.Nombre).ToListAsync(), "IdLocal", "Nombre", vm.IdLocal);
    }

    private async Task CargarDetalles(CierreFormViewModel vm)
    {
        vm.Detalles = await _context.StockLocal.AsNoTracking()
            .Where(s => s.IdLocal == vm.IdLocal && s.Estado == 1 && s.IdInsumoNavigation.Estado == 1)
            .OrderBy(s => s.IdInsumoNavigation.Descripcion).ThenBy(s => s.IdInsumo)
            .Select(s => new CierreDetalleViewModel
            {
                IdInsumo = s.IdInsumo, Descripcion = s.IdInsumoNavigation.Descripcion,
                Unidad = s.IdInsumoNavigation.IdUnidadMedidaNavigation.Abreviatura, CantidadEsperada = s.CantidadActual
            }).ToListAsync();
    }
}
