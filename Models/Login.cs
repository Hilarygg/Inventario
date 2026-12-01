using Microsoft.Data.SqlClient;

namespace Inventario.Models;

public class Login : ConsultaBase
{
    public int usu_id { get; set; }
    public string usu_username { get; set; } = "";
    public string usu_nombre { get; set; } = "";
    public string usu_password { get; set; } = "";
    public int usu_rol { get; set; }
    public string usu_rolnombre { get; set; } = "";

    public bool Validar()
    {
        string query = @"SELECT u.usu_id, u.usu_nombre, u.usu_password, u.usu_rol, r.rol_nombre
                 FROM Usuario u
                 INNER JOIN Rol r ON r.rol_id = u.usu_rol
                 WHERE u.usu_username = @usu_username AND u.usu_activo = 1";

        Dictionary<string, object> parametros = new Dictionary<string, object>
        {
            { "@usu_username", usu_username }
        };

        SqlDataReader reader = null!;
        bool valido = false;

        try
        {
            ConsultaDB(ref reader, query, parametros);

            if (reader.Read() && BCrypt.Net.BCrypt.Verify(usu_password, reader.GetString(2)))
            {
                usu_id = reader.GetInt32(0);
                usu_nombre = reader.GetString(1);
                usu_rol = reader.GetInt32(3);
                usu_rolnombre = reader.GetString(4);
                valido = true;
            }
        }
        finally
        {
            reader?.Close();
        }

        usu_password = "";   // no dejar la contraseña escrita en el objeto
        return valido;
    }
}