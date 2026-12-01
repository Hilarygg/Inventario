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
    public string ven_motivoCancelacion { get; set; } = "";
    public DateTime ven_fechaCancelacion { get; set; }
    public Sucursal? ven_sucursal { get; set; }
    public Usuario? ven_usuario { get; set; }
    

}