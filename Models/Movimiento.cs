using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class Movimiento : ConsultaBase
{
    public int mov_id { get; set; }
    public string mov_tipo { get; set; } = "";
    public decimal mov_cantidad { get; set; }
    public decimal mov_stockAnterior { get; set;}
    public decimal mov_stockNuevo { get; set; }
    public DateTime mov_fecha { get; set; }
    public string mov_motivo { get; set; } = "";
    public Compra? mov_compra { get; set; }
    public Usuario? mov_usuario { get; set; }
    public Producto? mov_producto { get; set; }
    public Sucursal? mov_sucursal { get; set; }
    public Venta? mov_venta { get; set; }

    public List<Movimiento> MostrarMovimientos()
    {
        string query = @"SELECT 
                        m.mov_id, m.mov_tipo, m.mov_cantidad, m.mov_stockAnterior, m.mov_stockNuevo, m.mov_fecha
                        u.usu_id, u.usu_username, s.suc_id, s.suc_nombre
                        FROM Movimineto m
                        INNER JOIN Usuario ";

        SqlDataReader reader = null!;
        List<Movimiento> lista = new List<Movimiento>();
        ConsultaDB(ref reader, query);

        while(reader.Read())
        {
            lista.Add(new Movimiento
            {
                mov_id = reader.GetInt32(0),
                mov_tipo = reader.GetString(1),
                mov_cantidad = reader.GetInt32(2),
            });
        }
        return lista;

    }
}