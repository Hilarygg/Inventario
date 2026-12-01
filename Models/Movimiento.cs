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

    
}