using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class MetodoPago : ConsultaBase
{
    public int met_id { get; set; }
    public string met_nombre { get; set; } = "";
    public Activo? met_activo { get; set;}

    public List<MetodoPago> MostrarMetodosPago()
    {
        string query = @"
            SELECT met_id, met_nombre, met_activo
            FROM MetodoPago
            WHERE met_activo = 1
            ORDER BY met_nombre";

        SqlDataReader reader = null!;

        try
        {
            ConsultaDB(ref reader, query);
            
            List<MetodoPago> metodosPago = new List<MetodoPago>();

            while (reader.Read())
            {
                MetodoPago metodoPago = new MetodoPago
                {
                    met_id = reader.GetInt32(0),
                    met_nombre = reader.GetString(1),
                    met_activo = new Activo { act_id = reader.GetInt32(2) }
                };

                metodosPago.Add(metodoPago);
            }

            return metodosPago;
        }
        catch (Exception ex)
        {
            // Manejar la excepción según sea necesario
            throw new Exception("Error al obtener los métodos de pago: " + ex.Message);
        }
        finally
        {
            if (reader != null && !reader.IsClosed)
                reader.Close();
        }
    }

}