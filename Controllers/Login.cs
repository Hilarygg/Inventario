
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Inventario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Inventario.Controllers;

[AllowAnonymous]
public class LoginController : Controller
{
    public IActionResult Index()
    {
        CargarSucursales();
        return View(new Login());
    }

    [HttpPost]
    public async Task<IActionResult> Index(Login modelo, int sucursal)
    {
        var sucursales = CargarSucursales(sucursal);

        if (!modelo.Validar())
        {
            ViewBag.Error = "Usuario o contraseña incorrectos";
            return View(modelo);
        }

        var elegida = sucursales.FirstOrDefault(s => s.suc_id == sucursal);

        if (elegida == null)
        {
            ViewBag.Error = "Selecciona una sucursal.";
            return View(modelo);
        }

        bool esAdmin = modelo.usu_rol == 1;

        int? asignada = new Usuario()
            .ObtenerUsuario(modelo.usu_id)
            .usu_sucursal?.suc_id;

        if (!esAdmin && asignada != sucursal)
        {
            ViewBag.Error = "No tienes acceso a esa sucursal.";
            return View(modelo);
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, modelo.usu_id.ToString()),
            new Claim(ClaimTypes.Name, modelo.usu_nombre),
            new Claim("RolId", modelo.usu_rol.ToString()),
            new Claim(ClaimTypes.Role, modelo.usu_rolnombre),
            new Claim("SucursalId", elegida.suc_id.ToString()),
            new Claim("SucursalNombre", elegida.suc_nombre)
        };

        var identidad = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identidad)
        );

        return RedirectToAction("Panel", "Home");
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        return RedirectToAction("Index", "Home");
    }

    private List<Sucursal> CargarSucursales(int? seleccionada = null)
    {
        var lista = new Sucursal()
            .MostrarSucursal()
            .Where(s => s.suc_activo?.act_id == 1)
            .ToList();

        ViewBag.Sucursal = new SelectList(
            lista,
            "suc_id",
            "suc_nombre",
            seleccionada
        );

        return lista;
    }
}
