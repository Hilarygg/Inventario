    using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class Producto : ConsultaBase
{
    public int prod_id { get; set; }
    public string prod_nombre { get; set; } = "";
    public string prod_codigoBarras { get; set; } = "";
    public decimal prod_precio { get; set; }
    public string prod_imagen { get; set; } = "";
    public decimal prod_costo { get; set; }
    public string prod_codigo { get; set; } = "";
    public int prod_contenido {get; set;}
    public bool prod_granel { get; set; }
    public DateTime prod_fecha { get; set; }
    public Activo? prod_activo { get; set; }
    public Categoria? prod_categoria { get; set; }
    public Marca? prod_marca { get; set; }
    public Unidad? prod_unidad { get; set; }

    public List<Producto> MostrarProductos()
    {
        string query = @"SELECT p.prod_id, p.prod_imagen, p.prod_nombre, p.prod_contenido, u.uni_id, u.uni_abreviatura, p.prod_precioventa,
                m.mar_id, m.mar_nombre, c.cat_id, c.cat_nombre,
                p.prod_codigoBarras, a.act_id, a.act_nombre, p.prod_costoactual, p.prod_granel
         FROM Producto p
         INNER JOIN Marca m ON p.prod_marca = m.mar_id
         INNER JOIN Categoria c ON p.prod_categoria = c.cat_id
         INNER JOIN Activo a ON p.prod_activo = a.act_id
         INNER JOIN UnidadMedida u ON p.prod_unidad = u.uni_id
         ORDER BY p.prod_id DESC";

        SqlDataReader reader = null!;
        List<Producto> lista = new List<Producto>();
        ConsultaBase consultaBase = new ConsultaBase();
        ConsultaDB(ref reader, query);

        while (reader.Read())
        {
            Producto producto = new Producto()
            {
                prod_id = reader.GetInt32(0),
                prod_imagen = reader.IsDBNull(1) ? "" : reader.GetString(1),
                prod_nombre = reader.GetString(2),
                prod_contenido = reader.GetInt32(3),
                prod_unidad = new Unidad()
                {
                    uni_id = reader.GetInt32(4),
                    uni_abreviatura = reader.GetString(5)
                },
                prod_precio = reader.GetDecimal(6),
                prod_marca = new Marca()
                {
                    mar_id = reader.GetInt32(7),
                    mar_nombre = reader.GetString(8)
                },
                prod_categoria = new Categoria()
                { 
                    cat_id = reader.GetInt32(9), 
                    cat_nombre = reader.GetString(10),
                },
                prod_codigo = reader.GetString(11),
                prod_activo = new Activo()
                {
                    act_id = reader.GetInt32(12),
                    act_nombre = reader.GetString(13),
                },
                prod_costo = reader.GetDecimal(14),
                prod_granel = reader.GetBoolean(15),
            };
            lista.Add(producto);
        }
        return lista;
    }

        public List<Producto> MostrarProductosDestacados()
    {
        string query = @"SELECT TOP 6 p.prod_id, p.prod_imagen, p.prod_nombre, p.prod_precioventa,
                                m.mar_id, m.mar_nombre, p.prod_categoria
                            FROM Producto p
                            INNER JOIN Marca m ON p.prod_marca = m.mar_id";

        SqlDataReader reader = null!;
        List<Producto> lista = new List<Producto>();
        ConsultaBase consultaBase = new ConsultaBase();
        ConsultaDB(ref reader, query);

        while (reader.Read())
        {
            Producto producto = new Producto()
            {
                prod_id = reader.GetInt32(0),
                prod_imagen = reader.GetString(1),
                prod_nombre = reader.GetString(2),
                prod_precio = reader.GetDecimal(3),
                prod_marca = new Marca()
                {
                    mar_id = reader.GetInt32(4),
                    mar_nombre = reader.GetString(5)
                },
                prod_categoria = new Categoria { cat_id = reader.GetInt32(6) }
            };
            lista.Add(producto);
        }

        return lista;
    }

    public bool InsertProducto()
    {
        string query = @"
            INSERT INTO Producto (
                prod_nombre, prod_codigoBarras, prod_precioventa,
                prod_imagen, prod_costoactual, prod_fechaCreacion,
                prod_contenido, prod_activo, prod_categoria,
                prod_marca, prod_unidad, prod_granel
            )
            VALUES (
                @Nombre, @CodigoBarras, @Precio,
                @Imagen, @Costo, @Fecha,
                @Contenido, @Activo, @CategoriaId,
                @MarcaId, @UnidadId, @Granel
            );

            SELECT CAST(SCOPE_IDENTITY() AS INT);";

        Dictionary<string, object?> parameters = new Dictionary<string, object?>()
        {
            { "@Nombre", prod_nombre },
            { "@CodigoBarras", prod_codigoBarras ?? "" },
            { "@Precio", prod_precio },
            { "@Imagen", prod_imagen ?? "" },
            { "@Costo", prod_costo },
            { "@Fecha", DateTime.Now },
            { "@Contenido", prod_contenido },
            { "@Activo", prod_activo?.act_id },
            { "@CategoriaId", prod_categoria?.cat_id },
            { "@MarcaId", prod_marca?.mar_id },
            { "@UnidadId", prod_unidad?.uni_id },
            { "@Granel", prod_granel }
        };

        prod_id = ExecutedCommandWithIdentity(query, parameters);

        return prod_id > 0;
    }

    public bool EliminarProducto(int id)
    {
        string query = @"SET XACT_ABORT ON;
                        BEGIN TRANSACTION;
                        DELETE FROM HistorialPrecio WHERE his_producto = @Id;
                        DELETE FROM Producto WHERE prod_id = @Id;
                        COMMIT TRANSACTION;";

        Dictionary<string, object?> parameters = new Dictionary<string, object?>()
        {
            { "@Id", id }
        };

        return ExecutedCommand(query, parameters);
    }
    public bool ValidarProductoInactivo(int id)
    {
        string query = @"SELECT COUNT(*)
                        FROM Producto p
                        WHERE p.prod_id = @Id
                        AND p.prod_activo = (SELECT act_id FROM Activo WHERE act_nombre = 'Inactivo')";

        Dictionary<string, object> parametros = new Dictionary<string, object>()
        {
            {"@Id", id}
        };

        SqlDataReader reader = null!;
        ConsultaDB(ref reader, query, parametros);

        bool validar = reader.Read() && reader.GetInt32(0) > 0;
        reader.Close();

        return validar;
    } 

    public Producto ObtenerProducto(int prod_id)
    {
        string query = @"SELECT p.prod_id, p.prod_imagen, p.prod_nombre, p.prod_contenido, u.uni_id, u.uni_abreviatura, p.prod_precioventa,
                m.mar_id, m.mar_nombre, c.cat_id, c.cat_nombre,
                p.prod_codigoBarras, a.act_id, a.act_nombre, p.prod_costoactual, p.prod_granel
         FROM Producto p
         INNER JOIN Marca m ON p.prod_marca = m.mar_id
         INNER JOIN Categoria c ON p.prod_categoria = c.cat_id
         INNER JOIN Activo a ON p.prod_activo = a.act_id
         INNER JOIN UnidadMedida u ON p.prod_unidad = u.uni_id
         WHERE p.prod_id = @Id";

         Dictionary<string, dynamic> parametros = new Dictionary<string, dynamic>()
         {
            { "@Id", prod_id }
         };

         SqlDataReader reader = null!;
         Producto producto = new Producto();
         ConsultaDB(ref reader, query, parametros);

         if(reader.Read())
         {
            producto.prod_id = reader.GetInt32(0);
            producto.prod_imagen = reader.IsDBNull(1) ? "" : reader.GetString(1);
            producto.prod_nombre = reader.GetString(2);
            producto.prod_contenido = reader.GetInt32(3);
            producto.prod_unidad = new Unidad()
            {
                uni_id = reader.GetInt32(4),
                uni_abreviatura = reader.GetString(5)
            };
            producto.prod_precio = reader.GetDecimal(6);
            producto.prod_marca = new Marca()
            {
                mar_id = reader.GetInt32(7),
                mar_nombre = reader.GetString(8)
            };
            producto.prod_categoria = new Categoria()
            { 
                cat_id = reader.GetInt32(9), 
                cat_nombre = reader.GetString(10),
            };
            producto.prod_codigoBarras = reader.GetString(11);
            producto.prod_activo = new Activo()
            {
                act_id = reader.GetInt32(12),
                act_nombre = reader.GetString(13)
            };
            producto.prod_costo = reader.GetDecimal(14);
            prod_granel = reader.GetBoolean(15);

            reader.Close();
         }
         return producto;
    }

    public bool ActualizarProducto()
    {
        string query = @"UPDATE Producto SET prod_nombre = @Nombre, prod_codigoBarras = @CodigoBarras, prod_precioventa = @Precio, prod_imagen = @Imagen, prod_costoactual = @Costo, prod_contenido = @Contenido, prod_activo = @Activo, prod_categoria = @CategoriaId, prod_marca = @MarcaId, prod_unidad = @UnidadId, prod_granel = @Granel
                        WHERE prod_id = @Id";

        Dictionary<string, object?> parameters = new Dictionary<string, object?>()
        {
            { "@Nombre", prod_nombre },
            { "@CodigoBarras", prod_codigoBarras ?? "" },
            { "@Precio", prod_precio },
            { "@Imagen", prod_imagen ?? "" },
            { "@Costo", prod_costo },
            { "@Contenido", prod_contenido },
            { "@Activo", prod_activo?.act_id },
            { "@CategoriaId", prod_categoria?.cat_id },
            { "@MarcaId", prod_marca?.mar_id },
            { "@UnidadId", prod_unidad?.uni_id },
            { "@Id", prod_id },
            { "@Granel", prod_granel }
        };

        return ExecutedCommand(query, parameters);
    }

    public List<Producto> BuscarPrecios(string busqueda, int? categoria_id, string orden)
    {
        string ordenar = orden switch
        {
            "nombre" => "p.prod_nombre ASC",
            "menor" => "p.prod_precioventa ASC",
            "mayor" => "p.prod_precioventa DESC",
            _ => "p.prod_nombre ASC"
        };

        string query = $@"SELECT p.prod_id, p.prod_imagen, p.prod_nombre, p.prod_precioventa,
                                m.mar_id, m.mar_nombre, p.prod_categoria, p.prod_contenido, u.uni_id, u.uni_abreviatura
                        FROM Producto p
                        INNER JOIN Marca m ON p.prod_marca = m.mar_id
                        INNER JOIN UnidadMedida u ON p.prod_unidad = u.uni_id
                        WHERE (@CategoriaId IS NULL OR p.prod_categoria = @CategoriaId)
                        AND (@Busqueda IS NULL OR p.prod_nombre LIKE '%' + @Busqueda + '%'
                        OR m.mar_nombre LIKE '%' + @Busqueda + '%')
                        ORDER BY {ordenar}";

        object categoriaParam = categoria_id.HasValue
            ? (object)categoria_id.Value
            : DBNull.Value;

        object busquedaParam = string.IsNullOrWhiteSpace(busqueda)
            ? DBNull.Value
            : busqueda.Trim();

        Dictionary<string, dynamic> parameters = new Dictionary<string, dynamic>()
        {
            { "CategoriaId", categoriaParam },
            { "Busqueda", busquedaParam }
        };

        SqlDataReader reader = null!;
        List<Producto> lista = new List<Producto>();

        ConsultaDB(ref reader, query, parameters);

        while (reader.Read())
        {
            Producto producto = new Producto()
            {
                prod_id = reader.GetInt32(0),
                prod_imagen = reader.GetString(1),
                prod_nombre = reader.GetString(2),
                prod_precio = reader.GetDecimal(3),
                prod_marca = new Marca()
                {
                    mar_id = reader.GetInt32(4),
                    mar_nombre = reader.GetString(5)
                },
                prod_categoria = new Categoria()
                {
                    cat_id = reader.GetInt32(6)
                },
                prod_contenido = reader.GetInt32(7),
                prod_unidad = new Unidad()
                {
                    uni_id = reader.GetInt32(8),
                    uni_abreviatura = reader.GetString(9)
                }
            };

            lista.Add(producto);
        }

        return lista;
    }
}