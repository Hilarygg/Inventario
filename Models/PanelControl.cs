using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class ActividadItem
{
    public DateTime Fecha { get; set; }
    public string Tipo { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal Monto { get; set; }
}

public class StockBajoItem
{
    public string Nombre { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Imagen { get; set; } = "";
    public decimal Stock { get; set; }
}

public class PanelVM
{
    public decimal VentasTotal { get; set; }
    public int VentasCount { get; set; }
    public decimal ComprasTotal { get; set; }
    public int ComprasCount { get; set; }
    public decimal Ganancia { get; set; }
    public int Productos { get; set; }

    public List<string> Etiquetas { get; set; } = new();
    public List<decimal> SerieVentas { get; set; } = new();
    public List<decimal> SerieCompras { get; set; } = new();

    public List<ActividadItem> Actividad { get; set; } = new();
    public List<StockBajoItem> StockBajo { get; set; } = new();

    public decimal Margen => VentasTotal > 0 ? Ganancia / VentasTotal * 100 : 0;
}

public class PanelControl : ConsultaBase
{
    // Ejecuta una consulta y devuelve sus filas como arreglos de valores.
    private List<object[]> Leer(string query, DateTime? desde = null, DateTime? hasta = null)
    {
        SqlDataReader reader = null!;
        var filas = new List<object[]>();

        if (desde == null)
            ConsultaDB(ref reader, query);
        else
            ConsultaDB(ref reader, query, new Dictionary<string, object>
            {
                { "@Desde", desde.Value },
                { "@Hasta", hasta!.Value }
            });

        while (reader.Read())
        {
            var fila = new object[reader.FieldCount];
            reader.GetValues(fila);
            filas.Add(fila);
        }
        reader.Close();

        return filas;
    }

    private static int Cubeta(DateTime fecha, bool porMes) =>
        porMes ? fecha.Month - 1 : Math.Min((fecha.Day - 1) / 7, 3);

    public PanelVM ObtenerPanel(DateTime desde, DateTime hasta, bool porMes)
    {
        var vm = new PanelVM();

        var ventas = Leer(@"SELECT COUNT(*), ISNULL(SUM(ven_total), 0) FROM Venta
                            WHERE ven_estado <> 'Cancelada' AND ven_fecha >= @Desde AND ven_fecha < @Hasta",
                          desde, hasta)[0];
        vm.VentasCount = Convert.ToInt32(ventas[0]);
        vm.VentasTotal = Convert.ToDecimal(ventas[1]);

        var compras = Leer(@"SELECT COUNT(*), ISNULL(SUM(com_total), 0) FROM Compra
                             WHERE com_estado <> 'Cancelada' AND com_fechaCreacion >= @Desde AND com_fechaCreacion < @Hasta",
                           desde, hasta)[0];
        vm.ComprasCount = Convert.ToInt32(compras[0]);
        vm.ComprasTotal = Convert.ToDecimal(compras[1]);

        // Ganancia estimada: lo vendido menos el costo actual de lo vendido.
        vm.Ganancia = Convert.ToDecimal(Leer(@"
            SELECT ISNULL(SUM(d.det_subtotal - d.det_cantidad * p.prod_costoactual), 0)
            FROM DetalleVenta d
            INNER JOIN Venta v ON v.ven_id = d.det_venta
            INNER JOIN Producto p ON p.prod_id = d.det_producto
            WHERE v.ven_estado <> 'Cancelada' AND v.ven_fecha >= @Desde AND v.ven_fecha < @Hasta",
            desde, hasta)[0][0]);

        vm.Productos = Convert.ToInt32(Leer(@"
            SELECT COUNT(*) FROM Producto
            WHERE prod_activo = (SELECT act_id FROM Activo WHERE act_nombre = 'Activo')")[0][0]);

        // Gráfica: por semana del mes (4 cubetas) o por mes del año (12 cubetas).
        int cubetas = porMes ? 12 : 4;
        var serieVentas = new decimal[cubetas];
        var serieCompras = new decimal[cubetas];

        foreach (var f in Leer(@"SELECT CAST(ven_fecha AS DATE), SUM(ven_total) FROM Venta
                                 WHERE ven_estado <> 'Cancelada' AND ven_fecha >= @Desde AND ven_fecha < @Hasta
                                 GROUP BY CAST(ven_fecha AS DATE)", desde, hasta))
            serieVentas[Cubeta(Convert.ToDateTime(f[0]), porMes)] += Convert.ToDecimal(f[1]);

        foreach (var f in Leer(@"SELECT CAST(com_fechaCreacion AS DATE), SUM(com_total) FROM Compra
                                 WHERE com_estado <> 'Cancelada' AND com_fechaCreacion >= @Desde AND com_fechaCreacion < @Hasta
                                 GROUP BY CAST(com_fechaCreacion AS DATE)", desde, hasta))
            serieCompras[Cubeta(Convert.ToDateTime(f[0]), porMes)] += Convert.ToDecimal(f[1]);

        vm.Etiquetas = porMes
            ? new List<string> { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" }
            : new List<string> { "Semana 1", "Semana 2", "Semana 3", "Semana 4" };
        vm.SerieVentas = serieVentas.ToList();
        vm.SerieCompras = serieCompras.ToList();

        // Actividad reciente: últimas ventas y compras, sin importar el periodo.
        vm.Actividad = Leer(@"
            SELECT TOP 6 fecha, tipo, descripcion, monto FROM (
                SELECT v.ven_fecha AS fecha, 'Venta' AS tipo, v.ven_folio AS descripcion, v.ven_total AS monto
                FROM Venta v WHERE v.ven_estado <> 'Cancelada'
                UNION ALL
                SELECT c.com_fechaCreacion, 'Compra', pr.pro_nombre, c.com_total
                FROM Compra c INNER JOIN Proveedor pr ON pr.pro_id = c.com_proveedor
                WHERE c.com_estado <> 'Cancelada'
            ) x ORDER BY fecha DESC")
            .Select(f => new ActividadItem
            {
                Fecha = Convert.ToDateTime(f[0]),
                Tipo = f[1].ToString() ?? "",
                Descripcion = f[2].ToString() ?? "",
                Monto = Convert.ToDecimal(f[3])
            }).ToList();

        // Stock bajo: menos de 10 piezas en total (todas las sucursales).
        vm.StockBajo = Leer(@"
            SELECT TOP 5 p.prod_nombre, ISNULL(p.prod_imagen, ''), SUM(i.inv_cantidad) AS cant
            FROM Producto p
            INNER JOIN Inventario i ON i.inv_producto = p.prod_id
            WHERE p.prod_activo = (SELECT act_id FROM Activo WHERE act_nombre = 'Activo')
            GROUP BY p.prod_id, p.prod_nombre, p.prod_imagen
            HAVING SUM(i.inv_cantidad) < 10
            ORDER BY cant ASC")
            .Select(f => new StockBajoItem
            {
                Nombre = f[0].ToString() ?? "",
                Marca = f[1].ToString() ?? "",
                Imagen = f[2].ToString() ?? "",
                Stock = Convert.ToDecimal(f[3])
            }).ToList();

        return vm;
    }
}