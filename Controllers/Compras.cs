
using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Inventario.Controllers;

public class ComprasController : Controller
{
    // =========================================================
    // OBTENER SUCURSAL ACTUAL
    // =========================================================

    private int ObtenerSucursalActual()
    {
        int.TryParse(
            User.FindFirst("SucursalId")?.Value,
            out int sucursalId
        );

        return sucursalId;
    }

    // =========================================================
    // NUEVA COMPRA
    // =========================================================

    public IActionResult Nueva()
    {
        int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();

        ViewBag.Folio = new Compra().SiguienteFolio();

         var sucursal = new Sucursal().MostrarSucursal()
        .FirstOrDefault(s => s.suc_id == sucursalId);

        if (sucursal == null)
            return Forbid();

        ViewBag.Proveedores = new SelectList(
            new Proveedor().MostrarProveedores(),
            "pro_id",
            "pro_nombre"
        );

        // Ya no necesitamos seleccionar sucursal manualmente.
        ViewBag.SucursalId = sucursalId;
        ViewBag.SucursalNombre = sucursal.suc_nombre;

        return View(new Producto().MostrarProductos());
    }

    // =========================================================
    // HISTORIAL DE COMPRAS
    // =========================================================

    public IActionResult Historial(
        string? buscar,
        int? proveedor,
        int? usuario)
    {
        int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();

        var compras = new Compra().MostrarCompras(sucursalId);

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            compras = compras.Where(c =>
                c.com_folio.Contains(
                    buscar,
                    StringComparison.OrdinalIgnoreCase
                )).ToList();
        }

        if (proveedor.HasValue)
        {
            compras = compras.Where(c =>
                c.com_proveedor?.pro_id == proveedor.Value
            ).ToList();
        }

        if (usuario.HasValue)
        {
            compras = compras.Where(c =>
                c.com_usuario?.usu_id == usuario.Value
            ).ToList();
        }

        ViewBag.Buscar = buscar;

        ViewBag.Proveedor = new SelectList(
            new Proveedor().MostrarProveedores(),
            "pro_id",
            "pro_nombre",
            proveedor
        );

        ViewBag.Usuario = new SelectList(
            new Usuario().MostrarUsuarios(sucursalId),
            "usu_id",
            "usu_username",
            usuario
        );

        return View(compras);
    }

    // =========================================================
    // DETALLE DE COMPRA
    // =========================================================

    public IActionResult Detalle(int id)
    {
        int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();

        // MostrarCompras ya filtra por sucursal.
        var compra = new Compra()
            .MostrarCompras(sucursalId)
            .FirstOrDefault(c => c.com_id == id);

        if (compra == null)
            return NotFound();

        ViewBag.Detalle = new DetalleCompra()
            .MostrarDetalleCompra(id);

        return View(compra);
    }

    // =========================================================
    // GUARDAR COMPRA
    // =========================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Guardar(
        int proveedor,
        DateTime fecha,
        int[] productoId,
        decimal[] cantidad,
        decimal[] costo,
        decimal[] precio)
    {
        int sucursalId = ObtenerSucursalActual();

        int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out int usuarioId
        );

        if (sucursalId <= 0 || usuarioId <= 0)
            return Forbid();

        if (proveedor <= 0)
        {
            TempData["Error"] = "Selecciona un proveedor.";
            return RedirectToAction("Nueva");
        }

        var compra = new Compra
        {
            com_fechaCreacion = fecha,

            com_proveedor = new Proveedor
            {
                pro_id = proveedor
            },

            // La sucursal siempre se obtiene del Claim.
            com_sucursal = new Sucursal
            {
                suc_id = sucursalId
            },

            com_usuario = new Usuario
            {
                usu_id = usuarioId
            }
        };

        string? folio = compra.GuardarCompra(
            productoId,
            cantidad,
            costo,
            precio
        );

        if (folio != null)
        {
            TempData["Exito"] =
                $"Compra {folio} registrada correctamente.";
        }
        else
        {
            TempData["Error"] =
                "No se pudo registrar la compra.";
        }

        return RedirectToAction("Nueva");
    }
}
