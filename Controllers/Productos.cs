
using Inventario.Models;
using Inventario.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Inventario.Controllers;

public class ProductoController : Controller
{
    private readonly ImagenService _imagen;

    // Configuración de paginación
    private const int ProductosPorPagina = 20;

    public ProductoController(ImagenService imagen)
    {
        _imagen = imagen;
    }

    // ==========================================
    // LISTA DE PRODUCTOS
    // ==========================================

    public IActionResult Index(
        string? buscar,
        int? categoria,
        int? unidad,
        int? estado = 1,
        int pagina = 1)
    {
        var productos = ObtenerProductosFiltrados(
            buscar, categoria, unidad, estado);

        int totalProductos = productos.Count;

        int totalPaginas = (int)Math.Ceiling(
            totalProductos / (double)ProductosPorPagina);

        totalPaginas = Math.Max(totalPaginas, 1);

        pagina = Math.Clamp(pagina, 1, totalPaginas);

        // Obtener únicamente los 20 productos correspondientes.
        productos = productos
            .Skip((pagina - 1) * ProductosPorPagina)
            .Take(ProductosPorPagina)
            .ToList();

        PrepararFiltros(categoria, unidad, estado);

        ViewBag.Buscar = buscar;
        ViewBag.Pagina = pagina;
        ViewBag.TotalPaginas = totalPaginas;
        ViewBag.TotalProductos = totalProductos;

        return View(productos);
    }

    // ==========================================
    // BÚSQUEDA DINÁMICA Y PAGINACIÓN AJAX
    // ==========================================

    [HttpGet]
    public IActionResult BuscarLista(
        string? buscar,
        int? categoria,
        int? unidad,
        int? estado = 1,
        int pagina = 1)
    {
        var productos = ObtenerProductosFiltrados(
            buscar, categoria, unidad, estado);

        int totalProductos = productos.Count;

        int totalPaginas = (int)Math.Ceiling(
            totalProductos / (double)ProductosPorPagina);

        totalPaginas = Math.Max(totalPaginas, 1);

        pagina = Math.Clamp(pagina, 1, totalPaginas);

        productos = productos
            .Skip((pagina - 1) * ProductosPorPagina)
            .Take(ProductosPorPagina)
            .ToList();

        ViewBag.Pagina = pagina;
        ViewBag.TotalPaginas = totalPaginas;
        ViewBag.TotalProductos = totalProductos;

        return PartialView("_TablaProductos", productos);
    }

    // ==========================================
    // OBTENER Y FILTRAR PRODUCTOS
    // ==========================================

    private List<Producto> ObtenerProductosFiltrados(
        string? buscar,
        int? categoria,
        int? unidad,
        int? estado)
    {
        var productos = new Producto().MostrarProductos();

        // Búsqueda por nombre o código.
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            buscar = buscar.Trim();

            productos = productos
                .Where(p =>
                    (!string.IsNullOrEmpty(p.prod_nombre) &&
                     p.prod_nombre.Contains(
                         buscar,
                         StringComparison.OrdinalIgnoreCase))
                    ||
                    (!string.IsNullOrEmpty(p.prod_codigo) &&
                     p.prod_codigo.Contains(
                         buscar,
                         StringComparison.OrdinalIgnoreCase))
                )
                .ToList();
        }

        // Filtrar por categoría.
        if (categoria.HasValue)
        {
            productos = productos
                .Where(p => p.prod_categoria?.cat_id == categoria.Value)
                .ToList();
        }

        // Filtrar por estado.
        if (estado.HasValue)
        {
            productos = productos
                .Where(p => p.prod_activo?.act_id == estado.Value)
                .ToList();
        }

        // Filtrar por unidad.
        if (unidad.HasValue)
        {
            productos = productos
                .Where(p => p.prod_unidad?.uni_id == unidad.Value)
                .ToList();
        }

        return productos;
    }

    // ==========================================
    // PREPARAR FILTROS
    // ==========================================

    private void PrepararFiltros(
        int? categoria,
        int? unidad,
        int? estado)
    {
        ViewBag.Categorias = new SelectList(
            new Categoria().MostrarCategoriasPublico(),
            "cat_id",
            "cat_nombre",
            categoria);

        ViewBag.Estados = new SelectList(
            new Activo().MostrarActivos(),
            "act_id",
            "act_nombre",
            estado);

        ViewBag.Unidades = new SelectList(
            new Unidad().MostrarUnidades(),
            "uni_id",
            "uni_nombre",
            unidad);
    }

    // ==========================================
    // AGREGAR PRODUCTO
    // ==========================================

    [HttpPost]
    public IActionResult Agregar(Producto producto, IFormFile? imagen)
    {
        producto.prod_imagen = _imagen.Guardar(imagen, "Productos");

        if (producto.InsertProducto())
        {
            int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var usuarioId);

            new HistorialPrecio()
            {
                his_precioAnterior = 0,
                his_precioNuevo = producto.prod_precio,

                his_costoAnterior = 0,
                his_costoNuevo = producto.prod_costo,

                his_fechaCambio = DateTime.Now,

                his_producto = new Producto
                {
                    prod_id = producto.prod_id
                },

                his_usuario = new Usuario
                {
                    usu_id = usuarioId
                }

            }.InsertHistorialPrecio();

            TempData["Exito"] = "Producto agregado correctamente.";
        }
        else
        {
            TempData["Error"] = "No se pudo agregar el producto.";
        }

        return RedirectToAction("Index");
    }

    // ==========================================
    // MODIFICAR PRODUCTO - POST
    // ==========================================

    [HttpPost]
    public IActionResult Modificar(Producto producto, IFormFile? imagen)
    {
        var anterior = new Producto().ObtenerProducto(producto.prod_id);

        producto.prod_imagen = _imagen.Guardar(
            imagen,
            "Productos",
            producto.prod_imagen);

        if (producto.ActualizarProducto())
        {
            if (anterior != null &&
                anterior.prod_id != 0 &&
                (anterior.prod_precio != producto.prod_precio ||
                 anterior.prod_costo != producto.prod_costo))
            {
                int.TryParse(
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                    out var usuarioId);

                new HistorialPrecio()
                {
                    his_precioAnterior = anterior.prod_precio,
                    his_precioNuevo = producto.prod_precio,

                    his_costoAnterior = anterior.prod_costo,
                    his_costoNuevo = producto.prod_costo,

                    his_fechaCambio = DateTime.Now,

                    his_producto = new Producto
                    {
                        prod_id = producto.prod_id
                    },

                    his_usuario = new Usuario
                    {
                        usu_id = usuarioId
                    }

                }.InsertHistorialPrecio();
            }

            TempData["Exito"] = "Producto actualizado correctamente.";
        }
        else
        {
            TempData["Error"] = "No se pudo actualizar el producto.";
        }

        return RedirectToAction("Index");
    }

    // ==========================================
    // MODIFICAR PRODUCTO - GET
    // ==========================================

    [HttpGet]
    public IActionResult Modificar(int id)
    {
        var producto = new Producto().ObtenerProducto(id);

        if (producto == null || producto.prod_id == 0)
        {
            return NotFound();
        }

        ViewBag.Categorias = new SelectList(
            new Categoria().MostrarCategoriasPublico(),
            "cat_id",
            "cat_nombre",
            producto.prod_categoria?.cat_id);

        ViewBag.Estados = new SelectList(
            new Activo().MostrarActivos(),
            "act_id",
            "act_nombre",
            producto.prod_activo?.act_id);

        ViewBag.Unidades = new SelectList(
            new Unidad().MostrarUnidades(),
            "uni_id",
            "uni_nombre",
            producto.prod_unidad?.uni_id);

        return View(producto);
    }

    // ==========================================
    // ELIMINAR PRODUCTO
    // ==========================================

    [HttpPost]
    public IActionResult EliminarProducto(int id)
    {
        var producto = new Producto();

        if (!producto.ValidarProductoInactivo(id))
        {
            TempData["Error"] =
                "Producto Activo, no se puede eliminar. Cambie el estado a Inactivo para poder eliminarlo.";
        }
        else if (producto.EliminarProducto(id))
        {
            TempData["Exito"] =
                "Producto eliminado correctamente.";
        }
        else
        {
            TempData["Error"] =
                "No se pudo eliminar el producto. Puede tener ventas, compras o inventario asociados.";
        }

        return RedirectToAction("Index");
    }

    // ==========================================
    // CONSULTA DE PRECIOS
    // ==========================================

    [AllowAnonymous]
    public IActionResult Precios(
        int? categoria,
        string? buscar,
        string? orden,
        int pagina = 1)
    {
        List<Producto> productos =
            new Producto().BuscarPrecios(buscar, categoria, orden);

        int porPagina = 25;

        int totalPaginas = (int)Math.Ceiling(
            productos.Count / (double)porPagina);

        pagina = Math.Clamp(
            pagina,
            1,
            Math.Max(totalPaginas, 1));

        productos = productos
            .Skip((pagina - 1) * porPagina)
            .Take(porPagina)
            .ToList();

        ViewBag.Categorias =
            new Categoria().MostrarCategoriasPublico();

        ViewBag.CategoriaActual = categoria;
        ViewBag.Buscar = buscar;
        ViewBag.Orden = orden;
        ViewBag.Pagina = pagina;
        ViewBag.TotalPaginas = totalPaginas;

        return View(productos);
    }

    // ==========================================
// BÚSQUEDA DE PRODUCTOS PARA PRECIOS
// ==========================================

    [AllowAnonymous]
    [HttpGet]
    public IActionResult BuscarProductos(
        string? busqueda,
        int? categoria,
        string? orden)
    {
        var productos = new Producto().BuscarPrecios(
            busqueda,
            categoria,
            orden
        );

        return PartialView("_ListaProductos", productos);
    }

    // ==========================================
    // HISTORIAL DE PRECIOS
    // ==========================================

    public IActionResult HistorialPrecio(
        int? productoId,
        int? anio)
    {
        var productos = new Producto().MostrarProductos();

        anio ??= DateTime.Now.Year;

        if (productoId != null)
        {
            ViewBag.Historial =
                new HistorialPrecio().MostrarHistorial(
                    productoId.Value,
                    anio);

            var producto = productos.FirstOrDefault(
                p => p.prod_id == productoId.Value);

            ViewBag.ProductoNombre = producto?.prod_nombre;
            ViewBag.ProductoContenido =
                producto?.prod_contenido.ToString();

            ViewBag.ProductoUnidad =
                producto?.prod_unidad?.uni_abreviatura;
        }

        ViewBag.ProductoId = productoId;

        ViewBag.Anios = new SelectList(
            Enumerable.Range(DateTime.Now.Year - 5, 6).Reverse(),
            anio);

        return View(productos);
    }
}
