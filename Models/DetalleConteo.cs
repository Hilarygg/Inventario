using System.Text;
using Microsoft.Data.SqlClient;
namespace Inventario.Models;

public class DetalleConteo : ConsultaBase
{
    public int det_id { get; set; }
    public decimal det_cantidadSistema { get; set; }
    public decimal? det_cantidadContada { get; set; }
    public decimal? det_diferencia { get; set; }
    public Producto? det_producto { get; set; }

    public List<DetalleConteo> MostrarDetalle(int conteoId)
    {
        string query = @"SELECT d.det_id, d.det_cantidadSistema, d.det_cantidadContada, d.det_diferencia,
                                p.prod_id, p.prod_nombre, p.prod_imagen, p.prod_contenido,
                                u.uni_abreviatura
                         FROM DetalleConteo d
                         INNER JOIN Producto p ON p.prod_id = d.det_producto
                         LEFT JOIN UnidadMedida u ON u.uni_id = p.prod_unidad
                         WHERE d.det_conteoinventario = @Conteo
                         ORDER BY p.prod_nombre";

        Dictionary<string, object> parametros = new Dictionary<string, object>() { { "@Conteo", conteoId } };

        SqlDataReader reader = null!;
        List<DetalleConteo> lista = new List<DetalleConteo>();
        ConsultaDB(ref reader, query, parametros);

        while (reader.Read())
        {
            lista.Add(new DetalleConteo()
            {
                det_id = reader.GetInt32(0),
                det_cantidadSistema = Convert.ToDecimal(reader.GetValue(1)),
                det_cantidadContada = reader.IsDBNull(2) ? null : Convert.ToDecimal(reader.GetValue(2)),
                det_diferencia = reader.IsDBNull(3) ? null : Convert.ToDecimal(reader.GetValue(3)),
                det_producto = new Producto()
                {
                    prod_id = reader.GetInt32(4),
                    prod_nombre = reader.GetString(5),
                    prod_imagen = reader.IsDBNull(6) ? "" : reader.GetString(6),
                    prod_contenido = reader.IsDBNull(7) ? 0 : reader.GetInt32(7),
                    prod_unidad = reader.IsDBNull(8) ? null : new Unidad { uni_abreviatura = reader.GetString(8) }
                }
            });
        }
        reader.Close();

        return lista;
    }

    public bool GuardarConteo(int conteoId, int[] detalleId, decimal[] contada)
    {
        if (detalleId.Length == 0 || detalleId.Length != contada.Length || contada.Any(c => c < 0))
            return false;

        var sql = new StringBuilder("SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRANSACTION;");
        var parametros = new Dictionary<string, object?>() { { "@Conteo", conteoId } };

        for (int i = 0; i < detalleId.Length; i++)
        {
            sql.Append($@"
                UPDATE DetalleConteo
                SET det_cantidadContada = @C{i}, det_diferencia = @C{i} - det_cantidadSistema
                WHERE det_id = @D{i} AND det_conteoinventario = @Conteo;");
            parametros[$"@D{i}"] = detalleId[i];
            parametros[$"@C{i}"] = contada[i];
        }

        sql.Append(@"
            UPDATE i
            SET i.inv_cantidad = d.det_cantidadContada, i.inv_fechaActualizacion = GETDATE()
            FROM Inventario i
            INNER JOIN ConteoInventario c ON c.coninv_id = @Conteo AND c.coninv_sucursal = i.inv_sucursal
            INNER JOIN DetalleConteo d ON d.det_conteoinventario = c.coninv_id AND d.det_producto = i.inv_producto
            WHERE d.det_diferencia <> 0;

            INSERT INTO Inventario (inv_producto, inv_sucursal, inv_cantidad, inv_fechaActualizacion)
            SELECT d.det_producto, c.coninv_sucursal, d.det_cantidadContada, GETDATE()
            FROM DetalleConteo d
            INNER JOIN ConteoInventario c ON c.coninv_id = d.det_conteoinventario
            WHERE d.det_conteoinventario = @Conteo
              AND NOT EXISTS (SELECT 1 FROM Inventario i WHERE i.inv_producto = d.det_producto AND i.inv_sucursal = c.coninv_sucursal);

            UPDATE ConteoInventario SET coninv_estado = 'Finalizado' WHERE coninv_id = @Conteo;
            COMMIT TRANSACTION;");

        return ExecutedCommand(sql.ToString(), parametros);
    }
}