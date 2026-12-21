
using Microsoft.Data.SqlClient;
using System.Globalization;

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

    public decimal Margen =>
        VentasTotal > 0 ? Ganancia / VentasTotal * 100 : 0;
}

public class PanelControl : ConsultaBase
{
    private List<object[]> Leer(
        string query,
        int sucursalId,
        DateTime? desde = null,
        DateTime? hasta = null)
    {
        SqlDataReader reader = null!;
        var filas = new List<object[]>();

        var parametros = new Dictionary<string, object>
        {
            { "@SucursalId", sucursalId }
        };

        if (desde.HasValue && hasta.HasValue)
        {
            parametros.Add("@Desde", desde.Value);
            parametros.Add("@Hasta", hasta.Value);
        }

        ConsultaDB(ref reader, query, parametros);

        try
        {
            while (reader.Read())
            {
                var fila = new object[reader.FieldCount];
                reader.GetValues(fila);
                filas.Add(fila);
            }
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
                reader.Close();
        }

        return filas;
    }

    public PanelVM ObtenerPanel(
        DateTime desde,
        DateTime hasta,
        bool porMes,
        int sucursalId)
    {
        var vm = new PanelVM();

        // ==========================================
        // 1. TOTAL DE VENTAS
        // ==========================================

        var ventas = Leer(@"
            SELECT
                COUNT(*),
                ISNULL(SUM(ven_total), 0)
            FROM Venta
            WHERE ven_estado <> 'Cancelada'
              AND ven_sucursal = @SucursalId
              AND ven_fecha >= @Desde
              AND ven_fecha < @Hasta",
            sucursalId, desde, hasta).First();

        vm.VentasCount = Convert.ToInt32(ventas[0]);
        vm.VentasTotal = Convert.ToDecimal(ventas[1]);

        // ==========================================
        // 2. TOTAL DE COMPRAS
        // ==========================================

        var compras = Leer(@"
            SELECT
                COUNT(*),
                ISNULL(SUM(com_total), 0)
            FROM Compra
            WHERE com_estado <> 'Cancelada'
              AND com_sucursal = @SucursalId
              AND com_fechaCreacion >= @Desde
              AND com_fechaCreacion < @Hasta",
            sucursalId, desde, hasta).First();

        vm.ComprasCount = Convert.ToInt32(compras[0]);
        vm.ComprasTotal = Convert.ToDecimal(compras[1]);

        // ==========================================
        // 3. GANANCIA ESTIMADA
        // ==========================================

        var ganancia = Leer(@"
            SELECT ISNULL(
                SUM(d.det_subtotal -
                    d.det_cantidad * p.prod_costoactual), 0)
            FROM DetalleVenta d
            INNER JOIN Venta v
                ON v.ven_id = d.det_venta
            INNER JOIN Producto p
                ON p.prod_id = d.det_producto
            WHERE v.ven_estado <> 'Cancelada'
              AND v.ven_sucursal = @SucursalId
              AND v.ven_fecha >= @Desde
              AND v.ven_fecha < @Hasta",
            sucursalId, desde, hasta).First();

        vm.Ganancia = Convert.ToDecimal(ganancia[0]);

        // ==========================================
        // 4. PRODUCTOS REGISTRADOS EN LA SUCURSAL
        // ==========================================

        vm.Productos = Convert.ToInt32(Leer(@"
            SELECT COUNT(*)
            FROM Producto
            WHERE prod_activo = (
                SELECT act_id
                FROM Activo
                WHERE act_nombre = 'Activo'
            )",
            sucursalId)[0][0]);

        // ==========================================
        // 5. GRÁFICA
        // ==========================================

        var cultura = CultureInfo.GetCultureInfo("es-MX");

        if (porMes)
        {
            // Este año: enero a diciembre.

            vm.Etiquetas = new List<string>
            {
                "Ene", "Feb", "Mar", "Abr",
                "May", "Jun", "Jul", "Ago",
                "Sep", "Oct", "Nov", "Dic"
            };

            var serieVentas = new decimal[12];
            var serieCompras = new decimal[12];

            var ventasMes = Leer(@"
                SELECT
                    MONTH(ven_fecha),
                    SUM(ven_total)
                FROM Venta
                WHERE ven_estado <> 'Cancelada'
                  AND ven_sucursal = @SucursalId
                  AND ven_fecha >= @Desde
                  AND ven_fecha < @Hasta
                GROUP BY MONTH(ven_fecha)",
                sucursalId, desde, hasta);

            foreach (var f in ventasMes)
            {
                int indice = Convert.ToInt32(f[0]) - 1;
                serieVentas[indice] = Convert.ToDecimal(f[1]);
            }

            var comprasMes = Leer(@"
                SELECT
                    MONTH(com_fechaCreacion),
                    SUM(com_total)
                FROM Compra
                WHERE com_estado <> 'Cancelada'
                  AND com_sucursal = @SucursalId
                  AND com_fechaCreacion >= @Desde
                  AND com_fechaCreacion < @Hasta
                GROUP BY MONTH(com_fechaCreacion)",
                sucursalId, desde, hasta);

            foreach (var f in comprasMes)
            {
                int indice = Convert.ToInt32(f[0]) - 1;
                serieCompras[indice] = Convert.ToDecimal(f[1]);
            }

            vm.SerieVentas = serieVentas.ToList();
            vm.SerieCompras = serieCompras.ToList();
        }
        else
        {
            // Mes actual o anterior:
            // Agrupación por semanas de lunes a domingo.

            var periodos = new List<(DateTime Inicio, DateTime Fin)>();

            DateTime cursor = desde.Date;
            DateTime ultimoDia = hasta.Date.AddDays(-1);

            while (cursor <= ultimoDia)
            {
                int diasDesdeLunes =
                    ((int)cursor.DayOfWeek + 6) % 7;

                DateTime finSemana =
                    cursor.AddDays(6 - diasDesdeLunes);

                if (finSemana > ultimoDia)
                    finSemana = ultimoDia;

                periodos.Add((cursor, finSemana));

                string etiqueta =
                    $"{cursor:dd}-{finSemana:dd} " +
                    finSemana.ToString("MMM", cultura);

                vm.Etiquetas.Add(etiqueta);

                cursor = finSemana.AddDays(1);
            }

            var serieVentas = new decimal[periodos.Count];
            var serieCompras = new decimal[periodos.Count];

            var ventasDiarias = Leer(@"
                SELECT
                    CAST(ven_fecha AS DATE),
                    SUM(ven_total)
                FROM Venta
                WHERE ven_estado <> 'Cancelada'
                  AND ven_sucursal = @SucursalId
                  AND ven_fecha >= @Desde
                  AND ven_fecha < @Hasta
                GROUP BY CAST(ven_fecha AS DATE)",
                sucursalId, desde, hasta);

            foreach (var f in ventasDiarias)
            {
                DateTime fecha = Convert.ToDateTime(f[0]);

                int indice = periodos.FindIndex(p =>
                    fecha >= p.Inicio && fecha <= p.Fin);

                if (indice >= 0)
                    serieVentas[indice] += Convert.ToDecimal(f[1]);
            }

            var comprasDiarias = Leer(@"
                SELECT
                    CAST(com_fechaCreacion AS DATE),
                    SUM(com_total)
                FROM Compra
                WHERE com_estado <> 'Cancelada'
                  AND com_sucursal = @SucursalId
                  AND com_fechaCreacion >= @Desde
                  AND com_fechaCreacion < @Hasta
                GROUP BY CAST(com_fechaCreacion AS DATE)",
                sucursalId, desde, hasta);

            foreach (var f in comprasDiarias)
            {
                DateTime fecha = Convert.ToDateTime(f[0]);

                int indice = periodos.FindIndex(p =>
                    fecha >= p.Inicio && fecha <= p.Fin);

                if (indice >= 0)
                    serieCompras[indice] += Convert.ToDecimal(f[1]);
            }

            vm.SerieVentas = serieVentas.ToList();
            vm.SerieCompras = serieCompras.ToList();
        }

        // ==========================================
        // 6. ACTIVIDAD RECIENTE DE LA SUCURSAL
        // ==========================================

        vm.Actividad = Leer(@"
            SELECT TOP 6
                fecha,
                tipo,
                descripcion,
                monto
            FROM (
                SELECT
                    v.ven_fecha AS fecha,
                    'Venta' AS tipo,
                    v.ven_folio AS descripcion,
                    v.ven_total AS monto
                FROM Venta v
                WHERE v.ven_estado <> 'Cancelada'
                  AND v.ven_sucursal = @SucursalId

                UNION ALL

                SELECT
                    c.com_fechaCreacion AS fecha,
                    'Compra' AS tipo,
                    pr.pro_nombre AS descripcion,
                    c.com_total AS monto
                FROM Compra c
                INNER JOIN Proveedor pr
                    ON pr.pro_id = c.com_proveedor
                WHERE c.com_estado <> 'Cancelada'
                  AND c.com_sucursal = @SucursalId
            ) x
            ORDER BY fecha DESC",
            sucursalId)
            .Select(f => new ActividadItem
            {
                Fecha = Convert.ToDateTime(f[0]),
                Tipo = f[1]?.ToString() ?? "",
                Descripcion = f[2]?.ToString() ?? "",
                Monto = Convert.ToDecimal(f[3])
            })
            .ToList();

        // ==========================================
        // 7. PRODUCTOS CON STOCK BAJO
        // ==========================================

        vm.StockBajo = Leer(@"
            SELECT TOP 5
                p.prod_nombre,
                ISNULL(p.prod_imagen, '') AS imagen,
                SUM(i.inv_cantidad) AS cant
            FROM Producto p
            INNER JOIN Inventario i
                ON i.inv_producto = p.prod_id
            WHERE p.prod_activo = (
                SELECT act_id
                FROM Activo
                WHERE act_nombre = 'Activo'
            )
              AND i.inv_sucursal = @SucursalId
            GROUP BY
                p.prod_id,
                p.prod_nombre,
                p.prod_imagen
            HAVING SUM(i.inv_cantidad) < 10
            ORDER BY cant ASC",
            sucursalId)
            .Select(f => new StockBajoItem
            {
                Nombre = f[0]?.ToString() ?? "",
                Imagen = f[1]?.ToString() ?? "",
                Stock = Convert.ToDecimal(f[2])
            })
            .ToList();

        return vm;
    }
}