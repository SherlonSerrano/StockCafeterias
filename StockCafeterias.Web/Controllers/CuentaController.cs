using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockCafeterias.Negocio.Servicios;
using StockCafeterias.Web.Models;

namespace StockCafeterias.Web.Controllers;

public class CuentaController : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel vm)
    {
        if (!ModelState.IsValid) return View(vm);
        UsuarioAutenticado? usuario;
        try { usuario = new AutenticacionServicio().IniciarSesion(vm.NombreUsuario, vm.Contrasena); }
        catch (Microsoft.Data.SqlClient.SqlException)
        {
            ModelState.AddModelError("", "No se pudo consultar la base de datos. Verifique la conexión.");
            return View(vm);
        }
        if (usuario == null)
        {
            ModelState.AddModelError("", "Usuario o contraseña incorrectos, o cuenta inactiva.");
            return View(vm);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario.IdUsuario.ToString()),
            new(ClaimTypes.Name, usuario.NombreUsuario),
            new(ClaimTypes.GivenName, usuario.NombreCompleto),
            new(ClaimTypes.Role, usuario.IdRol.ToString()),
            new("RolNombre", usuario.Rol)
        };
        if (usuario.IdLocal.HasValue)
            claims.Add(new Claim("IdLocal", usuario.IdLocal.Value.ToString()));
        var identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad));
        return Url.IsLocalUrl(vm.ReturnUrl) ? LocalRedirect(vm.ReturnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccesoDenegado() => View();
}
