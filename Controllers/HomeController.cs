
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Inventario.Models;
using Microsoft.AspNetCore.Authorization;

namespace Inventario.Controllers;

public class HomeController : Controller
{
    [AllowAnonymous]
    public IActionResult Index()
    {
        Categoria categoria = new Categoria();

        ViewBag.Productos = new Producto().MostrarProductosDestacados();

        return View(categoria.MostrarCategorias());
    }

    [Authorize]
    public IActionResult Panel(string? periodo)
    {
        DateTime hoy = DateTime.Today;

        DateTime desde;
        DateTime hasta;
        string texto;

        switch (periodo)
        {
            case "anterior":
                desde = new DateTime(hoy.Year, hoy.Month, 1).AddMonths(-1);
                hasta = desde.AddMonths(1);
                texto = "Mes anterior";
                break;

            case "anio":
                desde = new DateTime(hoy.Year, 1, 1);
                hasta = desde.AddYears(1);
                texto = "Este año";
                break;

            default:
                periodo = "mes";

                desde = new DateTime(hoy.Year, hoy.Month, 1);
                hasta = desde.AddMonths(1);

                texto = "Este mes";
                break;
        }

        ViewBag.Periodo = periodo;
        ViewBag.PeriodoTexto = texto;

        PanelControl panel = new PanelControl();

        PanelVM modelo = panel.ObtenerPanel(
            desde,
            hasta,
            periodo == "anio"
        );

        return View(modelo);
    }

    [AllowAnonymous]
    public IActionResult Nosotros()
    {
        return View();
    }

    [AllowAnonymous]
    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel
        {
            RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
        });
    }
}
