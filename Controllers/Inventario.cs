using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace Inventario.Controllers;

public class InventarioController : Controller
{
     private int ObtenerSucursalActual()
    {
        int.TryParse(
            User.FindFirst("SucursalId")?.Value,
            out int sucursalId
        );

        return sucursalId;
    }

    public IActionResult Existencias(string? buscar, string? estado, int? sucursal, int? categoria)
    {   
        int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();

        var inventario = new Inventarios().MostrarInventario(sucursalId);

        if (!string.IsNullOrEmpty(buscar))
            inventario = inventario.Where(i => i.inv_producto!.prod_nombre.Contains(buscar, StringComparison.OrdinalIgnoreCase)).ToList();
        if (sucursal != null)
            inventario = inventario.Where(i => i.inv_sucursal?.suc_id == sucursal).ToList();
        if (categoria != null)
            inventario = inventario.Where(i => i.inv_producto?.prod_categoria?.cat_id == categoria).ToList();
        if (!string.IsNullOrEmpty(estado))
            inventario = inventario.Where(i => i.Estado == estado).ToList();

        var resumen = new Inventarios().ObtenerResumen(sucursalId);
        ViewBag.Total = resumen.total;
        ViewBag.ConStock = resumen.conStock;
        ViewBag.StockBajo = resumen.stockBajo;
        ViewBag.SinExistencias = resumen.sinExistencias;
        ViewBag.Productos = new Producto().MostrarProductos();

        ViewBag.Buscar = buscar;
        ViewBag.Estados = new SelectList(new[] { "Disponible", "Stock bajo", "Sin existencias" }, estado);
        ViewBag.Sucursal = new SelectList(new Sucursal().MostrarSucursal(), "suc_id", "suc_nombre", sucursal);
        ViewBag.Categorias = new SelectList(new Categoria().MostrarCategoriasPublico(), "cat_id", "cat_nombre", categoria);

        return View(inventario);
    }

    [HttpPost]
    public IActionResult AgregarInventario(Inventarios inventario)
    {
        if (inventario.InsertInventario())
            TempData["Exito"] = "Inventario agregado correctamente.";
        else
            TempData["Error"] = "No se pudo agregar el inventario.";

        return RedirectToAction("Existencias");
    }

    public IActionResult Ajuste()
    {
         int sucursalId = ObtenerSucursalActual();

        if (sucursalId <= 0)
            return Forbid();
            
        var resumen = new Inventarios().ObtenerResumen(sucursalId);
        ViewBag.Total = resumen.total;
        ViewBag.ConStock = resumen.conStock;

        ViewBag.Sucursal = new SelectList(new Sucursal().MostrarSucursal(), "suc_id", "suc_nombre");
        ViewBag.Categorias = new SelectList(new Categoria().MostrarCategoriasPublico(), "cat_id", "cat_nombre");
        ViewBag.Productos = new Producto().MostrarProductos();

        return View(new ConteoInventario().MostrarInventariado());
    }

    [HttpPost]
    public IActionResult RealizarInventario(string tipo, int sucursal, int? producto, int? categoria, string motivo)
    {
        int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var usuarioId);

        int id = new ConteoInventario().RealizarInventario(
            sucursal,
            tipo == "Categoria" ? categoria : null,
            tipo == "Producto" ? producto : null,
            usuarioId, tipo, motivo);

        if (id == 0)
        {
            TempData["Error"] = "No se pudo iniciar el inventariado.";
            return RedirectToAction("Ajuste");
        }

        return RedirectToAction("DetalleConteo", new { id });
    }

    public IActionResult DetalleConteo(int id)
    {
        var conteo = new ConteoInventario().MostrarInventariado().FirstOrDefault(c => c.coninv_id == id);
        if (conteo == null)
            return NotFound();

        ViewBag.Detalle = new DetalleConteo().MostrarDetalle(id);
        return View(conteo);
    }

    [HttpPost]
    public IActionResult FinalizarConteo(int id, int[] detalleId, decimal[] contada)
    {
        var conteo = new ConteoInventario().MostrarInventariado().FirstOrDefault(c => c.coninv_id == id);
        if (conteo == null)
            return NotFound();

        if (conteo.coninv_estado == "Finalizado")
        {
            TempData["Error"] = "Este conteo ya fue finalizado.";
            return RedirectToAction("Ajuste");
        }

        if (new DetalleConteo().GuardarConteo(id, detalleId, contada))
            TempData["Exito"] = "Conteo finalizado y stock ajustado.";
        else
            TempData["Error"] = "No se pudo finalizar el conteo.";

        return RedirectToAction("Ajuste");
    }
}