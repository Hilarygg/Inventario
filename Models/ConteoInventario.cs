using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class ConteoInventario : ConsultaBase
{
    public int coninv_id { get; set; }
    public DateTime coninv_fecha { get; set; }
    public string coninv_estado { get; set; } = "";
    public string coninv_tipo { get; set; } = "";
    public string coninv_motivo { get; set; } = "";
    public Sucursal? coninv_sucursal { get; set; }
    public Categoria? coninv_categoria {get; set;}
    public Usuario? coninv_usuario { get; set; }
    public Producto? coninv_producto { get; set; }

    public List<ConteoInventario> MostrarInventariado()
    {
        string query = @"SELECT c.coninv_id, c.coninv_fecha, c.coninv_estado,
                        s.suc_id, s.suc_nombre,
                        ca.cat_id, ca.cat_nombre,
                        u.usu_id, u.usu_nombre,
                        c.coninv_tipo,
                        p.prod_id, p.prod_nombre, p.prod_contenido,
                        un.uni_id, un.uni_abreviatura
                 FROM ConteoInventario c
                 INNER JOIN Sucursal s ON s.suc_id = c.coninv_sucursal
                 LEFT JOIN Categoria ca ON ca.cat_id = c.coninv_categoria
                 LEFT JOIN Producto p ON p.prod_id = c.coninv_producto
                 LEFT JOIN UnidadMedida un ON un.uni_id = p.prod_unidad
                 INNER JOIN Usuario u ON u.usu_id = c.coninv_usuario
                 ORDER BY c.coninv_fecha DESC";

        SqlDataReader reader = null!;
        List<ConteoInventario> lista = new List<ConteoInventario>();

        ConsultaDB(ref reader, query);

        while(reader.Read())
        {
            ConteoInventario conteo = new ConteoInventario()
            {
                coninv_id = reader.GetInt32(0),
                coninv_fecha = reader.GetDateTime(1),
                coninv_estado = reader.GetString(2),
                coninv_sucursal = new Sucursal()
                {
                    suc_id = reader.GetInt32(3),
                    suc_nombre = reader.GetString(4)
                },
                coninv_categoria = reader.IsDBNull(5) ? null : new Categoria()
                {
                    cat_id = reader.GetInt32(5),
                    cat_nombre = reader.GetString(6)
                },
                coninv_usuario = new Usuario()
                {
                    usu_id = reader.GetInt32(7),
                    usu_nombre = reader.GetString(8)
                },
                coninv_tipo = reader.GetString(9),
                coninv_producto = reader.IsDBNull(10) ? null : new Producto()
                {
                    prod_id = reader.GetInt32(10),
                    prod_nombre = reader.GetString(11),
                    prod_contenido = reader.GetInt32(12),
                    prod_unidad =  reader.IsDBNull(13) ? null : new Unidad()
                    {
                        uni_id = reader.GetInt32(13),
                        uni_abreviatura = reader.GetString(14),
                    }
                },
            };lista.Add(conteo);
        }
        reader.Close();
        return lista;
    }

   public int RealizarInventario(int sucursal, int? categoria, int? producto, int usuario, string tipo, string motivo)
    {
        string query = @"SET NOCOUNT ON;
                        SET XACT_ABORT ON;
                        BEGIN TRANSACTION;

                        INSERT INTO ConteoInventario (coninv_sucursal, coninv_categoria, coninv_producto, coninv_usuario, coninv_tipo, coninv_motivo)
                        VALUES (@Sucursal, @Categoria, @Producto, @Usuario, @Tipo, @Motivo);

                        DECLARE @Id INT = SCOPE_IDENTITY();

                        INSERT INTO DetalleConteo (det_conteoinventario, det_producto, det_cantidadSistema)
                        SELECT @Id, p.prod_id, ISNULL(i.inv_cantidad, 0)
                        FROM Producto p
                        LEFT JOIN Inventario i ON i.inv_producto = p.prod_id AND i.inv_sucursal = @Sucursal
                        WHERE (@Tipo = 'Producto' AND p.prod_id = @Producto)
                            OR (@Tipo = 'Categoria' AND p.prod_categoria = @Categoria
                                AND p.prod_activo = (SELECT act_id FROM Activo WHERE act_nombre = 'Activo'));

                        COMMIT TRANSACTION;
                        SELECT @Id;";

        Dictionary<string, object> parametros = new Dictionary<string, object>()
        {
            { "@Sucursal", sucursal },
            { "@Categoria", (object?)categoria ?? DBNull.Value },
            { "@Producto", (object?)producto ?? DBNull.Value },
            { "@Usuario", usuario },
            { "@Tipo", tipo },
            { "@Motivo", motivo }
        };

        SqlDataReader reader = null!;
        try
        {
            ConsultaDB(ref reader, query, parametros);
            int id = reader.Read() ? reader.GetInt32(0) : 0;
            reader.Close();
            return id;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al iniciar el inventariado: " + ex.Message);
            return 0;
        }
    }
}