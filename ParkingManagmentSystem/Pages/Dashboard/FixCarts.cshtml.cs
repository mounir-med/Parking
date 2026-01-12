using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Dashboard
{
    public class FixCartsModel : PageModel
    {
        private readonly IConfiguration _configuration;
        public string DebugInfo = "";
        public string ActionResult = "";

        public FixCartsModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    
                    DebugInfo += "=== STRUCTURE ACTUELLE DE LA TABLE CARTS ===\n\n";

                    // Vérifier la structure de la table Carts
                    string sqlStructure = @"
                        SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE, COLUMN_DEFAULT
                        FROM INFORMATION_SCHEMA.COLUMNS 
                        WHERE TABLE_NAME = 'Carts'
                        ORDER BY ORDINAL_POSITION";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlStructure, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                DebugInfo += $"Colonne: {reader.GetString(0)}, Type: {reader.GetString(1)}, ";
                                DebugInfo += $"Nullable: {reader.GetString(2)}, Default: {(reader.IsDBNull(3) ? "NULL" : reader.GetString(3))}\n";
                            }
                        }
                    }

                    // Vérifier si la colonne TotalAmount existe
                    string sqlCheckColumn = @"
                        SELECT COUNT(*) 
                        FROM INFORMATION_SCHEMA.COLUMNS 
                        WHERE TABLE_NAME = 'Carts' AND COLUMN_NAME = 'TotalAmount'";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlCheckColumn, con))
                    {
                        int columnExists = (int)cmd.ExecuteScalar();
                        DebugInfo += $"\n=== COLONNE TOTALAMOUNT ===\n";
                        DebugInfo += $"Existe: {(columnExists > 0 ? "OUI" : "NON")}\n";
                    }

                    // Calculer les totaux par panier depuis CartItems
                    string sqlCartTotals = @"
                        SELECT c.CartId, c.Status, ISNULL(SUM(ci.TotalPrice), 0) as CalculatedTotal
                        FROM Carts c
                        LEFT JOIN CartItems ci ON c.CartId = ci.CartId
                        GROUP BY c.CartId, c.Status
                        ORDER BY c.CartId DESC";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlCartTotals, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "\n=== TOTAUX CALCULÉS PAR PANIER ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"CartId: {reader.GetInt32(0)}, Status: {reader.GetString(1)}, ";
                                DebugInfo += $"Total Calculé: {reader.GetDecimal(2)} DH\n";
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                DebugInfo += $"ERREUR: {ex.Message}";
            }

            return Page();
        }

        public IActionResult OnPost(string action)
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    
                    if (action == "addColumn")
                    {
                        // Ajouter la colonne TotalAmount à la table Carts
                        string sqlAddColumn = @"
                            ALTER TABLE Carts 
                            ADD TotalAmount decimal(10,2) DEFAULT 0.00";
                        
                        using (SqlCommand cmd = new SqlCommand(sqlAddColumn, con))
                        {
                            cmd.ExecuteNonQuery();
                            ActionResult = "Colonne TotalAmount ajoutée avec succès !";
                        }
                    }
                    else if (action == "updateTotals")
                    {
                        // Mettre à jour les totaux dans la table Carts
                        string sqlUpdateTotals = @"
                            UPDATE Carts 
                            SET TotalAmount = (
                                SELECT ISNULL(SUM(ci.TotalPrice), 0)
                                FROM CartItems ci
                                WHERE ci.CartId = Carts.CartId
                            )";
                        
                        using (SqlCommand cmd = new SqlCommand(sqlUpdateTotals, con))
                        {
                            int rowsAffected = cmd.ExecuteNonQuery();
                            ActionResult = $"Totaux mis à jour pour {rowsAffected} paniers !";
                        }
                    }
                    else if (action == "fixPrices")
                    {
                        // Corriger les prix manquants en calculant basé sur la durée
                        string sqlFixPrices = @"
                            UPDATE CartItems 
                            SET TotalPrice = CASE 
                                WHEN ExitTime IS NOT NULL THEN 
                                    DATEDIFF(MINUTE, EntryTime, ExitTime) * 0.5
                                ELSE 0
                            END
                            WHERE TotalPrice = 0 OR TotalPrice IS NULL";
                        
                        using (SqlCommand cmd = new SqlCommand(sqlFixPrices, con))
                        {
                            int rowsAffected = cmd.ExecuteNonQuery();
                            ActionResult = $"Prix corrigés pour {rowsAffected} articles du panier !\n";
                        }
                        
                        // Ensuite mettre à jour les totaux des paniers
                        string sqlUpdateTotals = @"
                            UPDATE Carts 
                            SET TotalAmount = (
                                SELECT ISNULL(SUM(ci.TotalPrice), 0)
                                FROM CartItems ci
                                WHERE ci.CartId = Carts.CartId
                            )";
                        
                        using (SqlCommand cmd = new SqlCommand(sqlUpdateTotals, con))
                        {
                            int cartsUpdated = cmd.ExecuteNonQuery();
                            ActionResult += $"Totaux mis à jour pour {cartsUpdated} paniers !";
                        }
                    }
                    else if (action == "fixRevenues")
                    {
                        // Calculer et afficher les revenus corrects
                        string sqlRevenues = @"
                            SELECT 
                                SUM(CASE WHEN Status = 'Completed' AND CAST(CreatedAt AS DATE) = CAST(GETDATE() AS DATE) THEN TotalAmount ELSE 0 END) as TodayRevenue,
                                SUM(CASE WHEN Status = 'Completed' AND MONTH(CreatedAt) = MONTH(GETDATE()) AND YEAR(CreatedAt) = YEAR(GETDATE()) THEN TotalAmount ELSE 0 END) as MonthRevenue,
                                SUM(CASE WHEN Status = 'Completed' THEN TotalAmount ELSE 0 END) as TotalRevenue
                            FROM Carts";
                        
                        using (SqlCommand cmd = new SqlCommand(sqlRevenues, con))
                        {
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    decimal todayRevenue = reader.GetDecimal(0);
                                    decimal monthRevenue = reader.GetDecimal(1);
                                    decimal totalRevenue = reader.GetDecimal(2);
                                    
                                    ActionResult = $"Revenus calculés:\n";
                                    ActionResult += $"- Aujourd'hui: {todayRevenue:F2} DH\n";
                                    ActionResult += $"- Ce mois: {monthRevenue:F2} DH\n";
                                    ActionResult += $"- Total: {totalRevenue:F2} DH";
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ActionResult = $"Erreur: {ex.Message}";
            }

            // Recharger les informations
            OnGet();
            return Page();
        }
    }
}