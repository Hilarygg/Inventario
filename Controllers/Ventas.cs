
using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Inventario.Controllers;

[Authorize]
public class VentasController : Controller
{

    private int ObtenerSucursalActual()
    {
        int.TryParse(
            User.FindFirst("SucursalId")?.Value,
            out int sucursalId
        );

        return sucursalId;
    }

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

        // Obtener existencias de la sucursal del usuario.
        var existencias = new Inventarios()
            .MostrarInventario(sucursalId.Value)
            .Where(i => i.inv_sucursal?.suc_id == sucursalId.Value
                    && i.inv_producto != null)
            .GroupBy(i => i.inv_producto!.prod_id)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(i => Convert.ToDecimal(i.inv_cantidad))
            );

        ViewBag.Existencias = existencias;

        return View(productos);
    }


    // =========================================================
    // GUARDAR VENTA
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Guardar(
        int[] productoId,
        decimal[] cantidad,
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

        // Consultar existencias actuales de la sucursal.
        var inventarioActual = new Inventarios()
            .MostrarInventario(sucursalId)
            .Where(i => i.inv_sucursal?.suc_id == sucursalId
                    && i.inv_producto != null)
            .GroupBy(i => i.inv_producto!.prod_id)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(i => Convert.ToDecimal(i.inv_cantidad))
            );

        // Validar cantidades solicitadas.
        foreach (var grupo in productoId
            .Select((id, index) => new
            {
                Producto = id,
                Cantidad = cantidad[index]
            })
            .GroupBy(x => x.Producto))
        {
            decimal solicitada = grupo.Sum(x => x.Cantidad);

            decimal disponible = inventarioActual.TryGetValue(
                grupo.Key, out var stock)
                    ? stock
                    : 0;

            if (grupo.Any(x => x.Cantidad <= 0) || solicitada > disponible)
            {
                TempData["Error"] =
                    $"Existencias insuficientes. Solicitadas: {solicitada}, disponibles: {disponible}.";

                return RedirectToAction(nameof(Nueva));
            }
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

    public IActionResult Historial(string? buscar, int? usuario, int? metodoPago)
    {
        int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();

        var ventas = new Venta().MostrarVentas(sucursalId);

        if (!String.IsNullOrEmpty(buscar))
            ventas = ventas.Where(v => v.ven_folio.Contains(buscar, StringComparison.OrdinalIgnoreCase)).ToList();
        if (usuario != null)
            ventas = ventas.Where(v => v.ven_usuario?.usu_id == usuario).ToList();
        if (metodoPago != null)
            ventas = ventas.Where(v => v.ven_metodoPago?.met_id == metodoPago).ToList();

        ViewBag.Buscar = buscar;
        ViewBag.Usuario = new SelectList(new Usuario().MostrarUsuarios(sucursalId), "usu_id", "usu_username", usuario);
        ViewBag.MetodoPago = new SelectList(new MetodoPago().MostrarMetodosPago(), "met_id", "met_nombre", metodoPago);
        return View(ventas);
    }

    public IActionResult Detalle(int id)
    {
        var venta = new Venta().MostrarVentas(ObtenerSucursalActual()).FirstOrDefault(v => v.ven_id == id);
        if(venta == null)
            return NotFound();

        ViewBag.Detalle = new DetalleVenta().MostrarDetalleVentas(id);
        return View(venta);
    }
}
