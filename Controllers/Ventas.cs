
using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace Inventario.Controllers;

[Authorize]
public class VentasController : Controller
{
    // =========================================================
    // NUEVA VENTA
    // =========================================================

    [HttpGet]
    public IActionResult Nueva()
    {
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int usuarioId))
        {
            return Forbid();
        }

        var usuario = new Usuario().ObtenerUsuario(usuarioId);

        if (usuario == null || usuario.usu_id <= 0)
            return Forbid();

        int? sucursalId = usuario.usu_sucursal?.suc_id;

        if (!sucursalId.HasValue || sucursalId.Value <= 0)
        {
            TempData["Error"] = "Tu usuario no tiene una sucursal asignada.";
            return RedirectToAction("Index", "Home");
        }

        ViewBag.Folio = new Venta().SiguienteFolio();

        ViewBag.Sucursal = new Sucursal()
            .MostrarSucursal()
            .FirstOrDefault(s => s.suc_id == sucursalId.Value)?.suc_nombre
            ?? "Sin sucursal";

        var productos = new Producto()
            .MostrarProductos()
            .Where(p => p.prod_activo?.act_id == 1)
            .ToList();

        return View(productos);
    }


    // =========================================================
    // GUARDAR VENTA
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Guardar(
        int[] productoId,
        int[] cantidad,
        string metodoPago,
        decimal montoRecibido)
    {
        // Obtener usuario autenticado.
        if (!int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int usuarioId))
        {
            return Forbid();
        }

        var usuario = new Usuario().ObtenerUsuario(usuarioId);

        if (usuario == null || usuario.usu_id <= 0)
        {
            TempData["Error"] = "No se pudo identificar al usuario.";
            return RedirectToAction(nameof(Nueva));
        }

        // Validar sucursal asignada.
        int sucursalId = usuario.usu_sucursal?.suc_id ?? 0;

        if (sucursalId <= 0)
        {
            TempData["Error"] = "Tu usuario no tiene una sucursal asignada.";
            return RedirectToAction(nameof(Nueva));
        }

        // Validar productos.
        if (productoId == null || cantidad == null ||
            productoId.Length == 0 ||
            productoId.Length != cantidad.Length)
        {
            TempData["Error"] = "Debes agregar productos válidos a la venta.";
            return RedirectToAction(nameof(Nueva));
        }

        // Construir venta.
        var venta = new Venta
        {
            ven_sucursal = new Sucursal
            {
                suc_id = sucursalId
            },

            ven_usuario = new Usuario
            {
                usu_id = usuarioId
            }
        };

        // Registrar venta.
        var (folio, error) = venta.GuardarVenta(
            productoId,
            cantidad,
            metodoPago,
            montoRecibido
        );

        if (folio != null)
        {
            TempData["Exito"] = $"Venta {folio} registrada correctamente.";
        }
        else
        {
            TempData["Error"] = error ?? "No se pudo registrar la venta.";
        }

        return RedirectToAction(nameof(Nueva));
    }
}
