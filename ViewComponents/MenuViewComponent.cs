using System.Data;
using Inventario.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace Inventario.ViewComponents;

public class MenuViewComponent : ViewComponent
{
    private readonly string _connectionString;

    public MenuViewComponent(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Falta la cadena de conexión DefaultConnection.");
    }
    

    public async Task<IViewComponentResult> InvokeAsync(string vista = "Default")
    {
        bool autenticado = UserClaimsPrincipal.Identity?.IsAuthenticated == true;
        bool soloSidebar = vista == "Sidebar";

        var menus = new List<Menu>();

        // Sin sesión rolId = 0 (no existe en RolMenu): solo salen los públicos.
        // Con sesión salen los públicos más los del rol, siempre con sus padres.
        int rolId = 0;
        if (autenticado)
            int.TryParse(UserClaimsPrincipal.FindFirst("RolId")?.Value, out rolId);

        string sql = @"
            WITH visibles AS (
                SELECT m.men_id
                FROM Menu m
                WHERE m.men_activo = 1
                AND (@soloSidebar = 0 OR m.men_mostrarSidebar = 1)
                AND (
                        m.men_publico = 1
                        OR EXISTS (
                            SELECT 1
                            FROM RolMenu rm
                            WHERE rm.romen_menu = m.men_id
                            AND rm.romen_rol = @rolId
                            AND rm.romen_puedeVer = 1
                        )
                )
            )
            SELECT men_id, men_nombre, men_ruta, men_icono, men_orden, men_padre
            FROM Menu
            WHERE men_activo = 1
              AND (men_id IN (SELECT men_id FROM visibles)
                   OR men_id IN (SELECT m.men_padre FROM Menu m
                                 WHERE m.men_id IN (SELECT men_id FROM visibles)))
            ORDER BY men_orden";

        await using var conn = new SqlConnection(_connectionString);
        await using var cmd = new SqlCommand(sql, conn);
        cmd.Parameters.Add("@rolId", SqlDbType.Int).Value = rolId;
        cmd.Parameters.Add("@soloSidebar", SqlDbType.Bit).Value = soloSidebar;

        await conn.OpenAsync();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            menus.Add(new Menu
            {
                men_id     = reader.GetInt32(0),
                men_nombre = reader.GetString(1),
                men_ruta   = reader.IsDBNull(2) ? null : reader.GetString(2),
                men_icono  = reader.IsDBNull(3) ? null : reader.GetString(3),
                men_orden  = reader.GetInt32(4),
                men_padre  = reader.IsDBNull(5) ? null : reader.GetInt32(5)
            });
        }

        // Con sesión, el Inicio público se oculta para no ver dos "Inicio"
        if (autenticado)
            menus.RemoveAll(m => m.men_ruta == "/Home/Index");

        var porPadre = menus.ToLookup(m => m.men_padre);

        List<MenuItemVM> Construir(int? padreId) =>
            porPadre[padreId]
                .Select(m => new MenuItemVM
                {
                    Nombre = m.men_nombre,
                    Ruta   = m.men_ruta,
                    Icono  = m.men_icono,
                    Hijos  = Construir(m.men_id)
                })
                .Where(x => x.Ruta != null || x.Hijos.Any())   // oculta grupos sin submenús visibles
                .ToList();

        var arbol = Construir(null);

        return View($"~/Views/Menu/{vista}.cshtml", arbol);
    }
}