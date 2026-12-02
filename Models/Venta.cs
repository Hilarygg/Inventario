
using System.Data;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class Venta : ConsultaBase
{
    public int ven_id { get; set; }
    public string ven_folio { get; set; } = "";
    public DateTime ven_fecha { get; set; }
    public decimal ven_subtotal { get; set; }
    public decimal ven_impuesto { get; set; }
    public decimal ven_total { get; set; }
    public decimal ven_montoRecibido { get; set; }
    public decimal ven_cambio { get; set; }
    public string ven_estado { get; set; } = "";
    public string? ven_motivoCancelacion { get; set; }
    public DateTime? ven_fechaCancelacion { get; set; }
    public MetodoPago? ven_metodoPago { get; set; } 
    public Sucursal? ven_sucursal { get; set; }
    public Usuario? ven_usuario { get; set; }


    // =========================================================
    // GENERAR SIGUIENTE FOLIO
    // =========================================================

    public string SiguienteFolio()
    {
        string query = @"
            SELECT TOP 1 ven_folio
            FROM Venta
            ORDER BY ven_id DESC";

        SqlDataReader reader = null!;
        string folio = "VEN-000000";

        ConsultaDB(ref reader, query);

        try
        {
            if (reader.Read())
                folio = reader.GetString(0);
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
                reader.Close();
        }

        int.TryParse(folio.Replace("VEN-", ""), out int ultimo);

        return $"VEN-{ultimo + 1:D6}";
    }


    // =========================================================
    // MOSTRAR VENTAS
    // =========================================================

    public List<Venta> MostrarVentas()
    {
        string query = @"
            SELECT
                v.ven_id,
                v.ven_folio,
                v.ven_fecha,
                v.ven_subtotal,
                v.ven_impuesto,
                v.ven_total,
                v.ven_montoRecibido,
                v.ven_cambio,
                v.ven_estado,
                v.ven_metodoPago,

                s.suc_id,
                s.suc_nombre,

                u.usu_id,
                u.usu_username

            FROM Venta v

            INNER JOIN Sucursal s
                ON s.suc_id = v.ven_sucursal

            INNER JOIN Usuario u
                ON u.usu_id = v.ven_usuario

            ORDER BY v.ven_id DESC";

        SqlDataReader reader = null!;
        List<Venta> lista = new();

        ConsultaDB(ref reader, query);

        try
        {
            while (reader.Read())
            {
                lista.Add(new Venta
                {
                    ven_id = reader.GetInt32(0),
                    ven_folio = reader.GetString(1),
                    ven_fecha = reader.GetDateTime(2),
                    ven_subtotal = reader.GetDecimal(3),
                    ven_impuesto = reader.GetDecimal(4),
                    ven_total = reader.GetDecimal(5),
                    ven_montoRecibido = reader.GetDecimal(6),
                    ven_cambio = reader.GetDecimal(7),
                    ven_estado = reader.GetString(8),
                    ven_metodoPago = new MetodoPago()
                    {
                        met_id = reader.GetInt32(9),
                        met_nombre = reader.GetString(10)
                    },
                    ven_sucursal = new Sucursal
                    {
                        suc_id = reader.GetInt32(11),
                        suc_nombre = reader.GetString(12)
                    },
                    ven_usuario = new Usuario
                    {
                        usu_id = reader.GetInt32(13),
                        usu_username = reader.GetString(14)
                    }
                });
            }
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
                reader.Close();
        }

        return lista;
    }


    // =========================================================
    // GUARDAR VENTA
    // =========================================================

    // Devuelve el folio de la venta guardada o el motivo del error.
    public (string? folio, string? error) GuardarVenta(
        int[] productoId,
        int[] cantidad,
        string metodoPago,
        decimal montoRecibido)
    {
        var metodos = new[]
        {
            "Efectivo",
            "Tarjeta",
        };

        // -----------------------------------------------------
        // VALIDACIONES
        // -----------------------------------------------------

        if (productoId == null || cantidad == null ||
            productoId.Length == 0 ||
            productoId.Length != cantidad.Length)
        {
            return (null, "La venta no tiene productos válidos.");
        }

        if (productoId.Any(p => p <= 0) ||
            cantidad.Any(c => c <= 0))
        {
            return (null, "Los productos y cantidades deben ser válidos.");
        }

        if (!metodos.Contains(metodoPago))
        {
            return (null, "Método de pago no válido.");
        }

        if (metodoPago == "Efectivo" && montoRecibido < 0)
        {
            return (null, "El monto recibido no puede ser negativo.");
        }

        if ((ven_sucursal?.suc_id ?? 0) <= 0)
        {
            return (null, "Tu usuario no tiene una sucursal asignada.");
        }

        if ((ven_usuario?.usu_id ?? 0) <= 0)
        {
            return (null, "No se pudo identificar al usuario que realiza la venta.");
        }

        // -----------------------------------------------------
        // AGRUPAR PRODUCTOS REPETIDOS
        // -----------------------------------------------------

        var productos = productoId
            .Select((id, index) => new
            {
                Producto = id,
                Cantidad = cantidad[index]
            })
            .GroupBy(p => p.Producto)
            .Select(g => new
            {
                Producto = g.Key,
                Cantidad = g.Sum(p => p.Cantidad)
            })
            .ToList();

        // -----------------------------------------------------
        // CONSTRUIR CONSULTA SQL
        // -----------------------------------------------------

        var sql = new StringBuilder(@"
            SET NOCOUNT ON;
            SET XACT_ABORT ON;

            BEGIN TRY

                BEGIN TRANSACTION;

                DECLARE @IdVenta INT;
                DECLARE @Folio VARCHAR(20);
                DECLARE @Msg NVARCHAR(200);
                DECLARE @Total DECIMAL(18,2);
                DECLARE @Monto DECIMAL(18,2) = @MontoRecibido;

                -- Crear venta temporal.
                INSERT INTO Venta
                (
                    ven_folio,
                    ven_fecha,
                    ven_subtotal,
                    ven_impuesto,
                    ven_total,
                    ven_montoRecibido,
                    ven_cambio,
                    ven_estado,
                    ven_metodoPago,
                    ven_sucursal,
                    ven_usuario
                )
                VALUES
                (
                    'PENDIENTE',
                    GETDATE(),
                    0,
                    0,
                    0,
                    0,
                    0,
                    'Completada',
                    @Metodo,
                    @Sucursal,
                    @Usuario
                );

                SET @IdVenta = SCOPE_IDENTITY();
        ");

        var parametros = new Dictionary<string, object>
        {
            { "@MontoRecibido", montoRecibido },
            { "@Metodo", metodoPago },
            { "@Sucursal", ven_sucursal!.suc_id },
            { "@Usuario", ven_usuario!.usu_id }
        };

        // -----------------------------------------------------
        // DESCONTAR EXISTENCIAS Y GUARDAR DETALLES
        // -----------------------------------------------------

        for (int i = 0; i < productos.Count; i++)
        {
            sql.Append($@"

                UPDATE Inventario
                SET
                    inv_cantidad = inv_cantidad - @C{i},
                    inv_fechaActualizacion = GETDATE()
                WHERE
                    inv_producto = @P{i}
                    AND inv_sucursal = @Sucursal
                    AND inv_cantidad >= @C{i};

                IF @@ROWCOUNT = 0
                BEGIN
                    SET @Msg =
                        N'Existencias insuficientes de ' +
                        ISNULL(
                            (SELECT prod_nombre
                             FROM Producto
                             WHERE prod_id = @P{i}),
                            N'un producto'
                        ) + N'.';

                    THROW 50001, @Msg, 1;
                END;

                -- Guardar detalle de venta.
                INSERT INTO DetalleVenta
                (
                    det_venta,
                    det_producto,
                    det_cantidad,
                    det_precioUnitario,
                    det_subtotal
                )
                SELECT
                    @IdVenta,
                    p.prod_id,
                    @C{i},
                    p.prod_precioventa,
                    p.prod_precioventa * @C{i}
                FROM Producto p
                WHERE p.prod_id = @P{i};

                IF @@ROWCOUNT = 0
                BEGIN
                    THROW 50003, N'No se encontró uno de los productos.', 1;
                END;
            ");

            parametros[$"@P{i}"] = productos[i].Producto;
            parametros[$"@C{i}"] = productos[i].Cantidad;
        }

        // -----------------------------------------------------
        // CALCULAR TOTAL Y ACTUALIZAR VENTA
        // -----------------------------------------------------

        sql.Append(@"

                SELECT
                    @Total = ISNULL(SUM(det_subtotal), 0)
                FROM DetalleVenta
                WHERE det_venta = @IdVenta;

                IF @Metodo <> N'Efectivo'
                    SET @Monto = @Total;

                IF @Monto < @Total
                BEGIN
                    THROW 50002, N'El monto recibido es menor al total.', 1;
                END;

                SET @Folio =
                    'VEN-' +
                    RIGHT(
                        '000000' + CAST(@IdVenta AS VARCHAR(10)),
                        6
                    );

                UPDATE Venta
                SET
                    ven_folio = @Folio,
                    ven_subtotal = @Total,
                    ven_impuesto = 0,
                    ven_total = @Total,
                    ven_montoRecibido = @Monto,
                    ven_cambio = @Monto - @Total
                WHERE ven_id = @IdVenta;

                COMMIT TRANSACTION;

                SELECT @Folio AS Folio;

            END TRY

            BEGIN CATCH

                IF @@TRANCOUNT > 0
                    ROLLBACK TRANSACTION;

                THROW;

            END CATCH;
        ");

        // -----------------------------------------------------
        // EJECUTAR CONSULTA
        // -----------------------------------------------------

        SqlDataReader reader = null!;

        try
        {
            ConsultaDB(ref reader, sql.ToString(), parametros);

            string? folio = reader.Read()
                ? reader.GetString(0)
                : null;

            return folio != null
                ? (folio, null)
                : (null, "No se pudo recuperar el folio de la venta.");
        }
        catch (SqlException ex)
        {
            Console.WriteLine("Error al guardar la venta: " + ex.Message);

            return (
                null,
                ex.Number >= 50000
                    ? ex.Message
                    : "Ocurrió un error al registrar la venta."
            );
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
                reader.Close();
        }
    }
}
