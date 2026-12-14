using System.Data;
using Microsoft.EntityFrameworkCore;
using StockCafeterias.Datos.Contexto;
using StockCafeterias.Entidades.Modelos;

namespace StockCafeterias.Negocio.Servicios;

public record ConteoCierre(int IdInsumo, decimal CantidadEsperada, decimal CantidadFinal);

public class CierreDiaServicio
{
    private readonly StockCafeteriasContext _context;
    public CierreDiaServicio(StockCafeteriasContext context) => _context = context;

    public async Task<int> RegistrarAsync(int idLocal, int idUsuario, string? observacion,
        IReadOnlyList<ConteoCierre> conteos)
    {
        await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var usuario = await _context.Usuario.AsNoTracking().SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Estado == 1);
            if (usuario == null || usuario.IdRol is not (1 or 2) ||
                (usuario.IdRol == 2 && usuario.IdLocal != idLocal))
                throw new InvalidOperationException("El usuario no tiene permisos para cerrar esta cafetería.");
            if (!await _context.Local.AnyAsync(l => l.IdLocal == idLocal && l.Estado == 1))
                throw new InvalidOperationException("Seleccione una cafetería activa.");
            if (observacion?.Length > 200)
                throw new InvalidOperationException("La observación admite hasta 200 caracteres.");

            var ahora = DateTime.Now;
            var hoy = ahora.Date;
            var manana = hoy.AddDays(1);
            if (await _context.CierreDia.AnyAsync(c => c.IdLocal == idLocal && c.Estado == 1 && c.FechaCierre >= hoy && c.FechaCierre < manana))
                throw new InvalidOperationException("Esta cafetería ya tiene un cierre registrado para hoy.");

            var stock = await _context.StockLocal.AsNoTracking()
                .Where(s => s.IdLocal == idLocal && s.Estado == 1 && s.IdInsumoNavigation.Estado == 1)
                .ToListAsync();
            if (stock.Count == 0 || conteos.Count != stock.Count || conteos.Select(c => c.IdInsumo).Distinct().Count() != conteos.Count)
                throw new InvalidOperationException("Complete todos los insumos del local. Vuelva a cargar el formulario si cambió el inventario.");
            var porInsumo = conteos.ToDictionary(c => c.IdInsumo);
            var cierre = new CierreDia
            {
                IdLocal = idLocal, IdUsuario = idUsuario, FechaCierre = ahora,
                Observacion = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim(), Estado = 1
            };
            foreach (var registro in stock)
            {
                if (!porInsumo.TryGetValue(registro.IdInsumo, out var conteo) || conteo.CantidadEsperada != registro.CantidadActual)
                    throw new InvalidOperationException("El stock cambió desde la consulta. Cargue nuevamente los insumos antes de registrar.");
                if (conteo.CantidadFinal < 0 || conteo.CantidadFinal > 99999999.99m || decimal.Round(conteo.CantidadFinal, 2) != conteo.CantidadFinal)
                    throw new InvalidOperationException("Los conteos deben ser no negativos y tener como máximo dos decimales.");
                cierre.DetalleCierre.Add(new DetalleCierre
                {
                    IdInsumo = registro.IdInsumo, CantidadEsperada = registro.CantidadActual,
                    CantidadFinal = conteo.CantidadFinal
                });
            }
            _context.CierreDia.Add(cierre);
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();
            return cierre.IdCierreDia;
        }
        catch
        {
            await transaccion.RollbackAsync();
            _context.ChangeTracker.Clear();
            throw;
        }
    }
}
