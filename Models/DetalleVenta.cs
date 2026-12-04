using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class DetalleVenta : ConsultaBase
{
    public int det_id { get; set; }
    public decimal det_cantidad { get; set; }
    public decimal det_precioUnitario { get; set; }
    public decimal det_subtotal { get; set; }
    public Venta? det_venta { get; set; }
    public Producto? det_producto { get; set; }

    public List<DetalleVenta> MostrarDetalleVentas(int ven_id)
    {
        string query = @"SELECT
                        d.det_id, d.det_cantidad, d.det_precioUnitario, d.det_subtotal, v.ven_id,
                        p.prod_id, p.prod_nombre, p.prod_imagen, p.prod_contenido,
                        u.uni_id, u.uni_abreviatura
                        FROM DetalleVenta d
                        INNER JOIN Venta v ON v.ven_id = d.det_venta
                        INNER JOIN Producto p On p.prod_id = d.det_producto
                        INNER JOIN UnidadMedida u ON u.uni_id = p.prod_unidad
                        WHERE v.ven_id = @Venta
                        ORDER BY v.ven_id";

        Dictionary<string, dynamic> parametros = new Dictionary<string, dynamic>()
        {
            {"@Venta", ven_id}
        };

        SqlDataReader reader = null!;
        List<DetalleVenta> lista = new List<DetalleVenta>();
        ConsultaDB(ref reader, query, parametros);

        while(reader.Read())
        {
            lista.Add(new DetalleVenta()
            {
                det_id = reader.GetInt32(0),
                det_cantidad = reader.GetDecimal(1),
                det_precioUnitario = reader.GetDecimal(2),
                det_subtotal = reader.GetDecimal(3),
                det_venta = new Venta { ven_id = reader.GetInt32(4) },
                det_producto = new Producto()
                {
                    prod_id = reader.GetInt32(5),
                    prod_nombre = reader.GetString(6),
                    prod_imagen = reader.IsDBNull(7) ? "" : reader.GetString(7),
                    prod_contenido = reader.GetInt32(8),
                    prod_unidad = new Unidad()
                    {
                        uni_id = reader.GetInt32(9),
                        uni_abreviatura = reader.GetString(10)
                    }

                }
            });
        }
        reader.Close();
        return lista;
    }
}