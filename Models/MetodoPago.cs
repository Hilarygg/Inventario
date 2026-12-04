using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class MetodoPago : ConsultaBase
{
    public int met_id { get; set; }
    public string met_nombre { get; set; } = "";
    public Activo? met_activo { get; set;}

}