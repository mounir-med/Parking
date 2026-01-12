using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Dashboard
{
    public class DebugRevenueModel : PageModel
    {
        private readonly IConfiguration _configuration;
        public string DebugInfo = "";

        public DebugRevenueModel(IConfiguration configuration)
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
                    
                    DebugInfo += "=== DEBUG REVENUS ===\n\n";

                    // 1. Vérifier tous les CartItems avec prix
                    string sqlAllCartItems = @"
                        SELECT ci.CartItemId, ci.RecordId, ci.TotalPrice, ci.VehiclePlate, ci.SlotNumber, ci.EntryTime
                        FROM CartItems ci
                        WHERE ci.TotalPrice > 0
                        ORDER BY ci.CartItemId DESC";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlAllCartItems, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "=== CART ITEMS AVEC PRIX > 0 ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"CartItemId: {reader.GetInt32(0)}, RecordId: {reader.GetInt32(1)}, ";
                                DebugInfo += $"Price: {reader.GetDecimal(2)}, Plate: {reader.GetString(3)}, ";
                                DebugInfo += $"Slot: {reader.GetString(4)}, Entry: {reader.GetDateTime(5)}\n";
                            }
                        }
                    }

                    // 2. Vérifier les ParkingRecords avec ExitTime
                    string sqlRecordsWithExit = @"
                        SELECT pr.RecordId, pr.EntryTime, pr.ExitTime, v.LicensePlate, ps.SlotNumber
                        FROM ParkingRecords pr
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE pr.ExitTime IS NOT NULL
                        ORDER BY pr.ExitTime DESC";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlRecordsWithExit, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "\n=== PARKING RECORDS AVEC EXITTIME ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"RecordId: {reader.GetInt32(0)}, Entry: {reader.GetDateTime(1)}, ";
                                DebugInfo += $"Exit: {reader.GetDateTime(2)}, Plate: {reader.GetString(3)}, Slot: {reader.GetString(4)}\n";
                            }
                        }
                    }

                    // 3. Tester la jointure exacte utilisée dans le dashboard
                    string sqlJoinTest = @"
                        SELECT ci.CartItemId, ci.RecordId, ci.TotalPrice, pr.ExitTime, ci.VehiclePlate
                        FROM CartItems ci
                        INNER JOIN ParkingRecords pr ON ci.RecordId = pr.RecordId
                        WHERE pr.ExitTime IS NOT NULL
                        ORDER BY pr.ExitTime DESC";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlJoinTest, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "\n=== JOINTURE CARTITEMS + PARKINGRECORDS ===\n";
                            decimal totalFound = 0;
                            while (reader.Read())
                            {
                                decimal price = reader.GetDecimal(2);
                                totalFound += price;
                                DebugInfo += $"CartItemId: {reader.GetInt32(0)}, RecordId: {reader.GetInt32(1)}, ";
                                DebugInfo += $"Price: {price}, ExitTime: {reader.GetDateTime(3)}, Plate: {reader.GetString(4)}\n";
                            }
                            DebugInfo += $"TOTAL TROUVÉ: {totalFound}\n";
                        }
                    }

                    // 4. Test de la requête exacte du dashboard - Aujourd'hui
                    string sqlTodayRevenue = @"
                        SELECT ISNULL(SUM(ci.TotalPrice), 0)
                        FROM CartItems ci
                        INNER JOIN ParkingRecords pr ON ci.RecordId = pr.RecordId
                        WHERE pr.ExitTime IS NOT NULL 
                        AND CAST(pr.ExitTime AS DATE) = CAST(GETDATE() AS DATE)";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlTodayRevenue, con))
                    {
                        decimal todayRevenue = (decimal)cmd.ExecuteScalar();
                        DebugInfo += $"\n=== REVENUS AUJOURD'HUI ===\n";
                        DebugInfo += $"Résultat: {todayRevenue}\n";
                        DebugInfo += $"Date aujourd'hui: {DateTime.Now:yyyy-MM-dd}\n";
                    }

                    // 5. Test de la requête exacte du dashboard - Ce mois
                    string sqlMonthRevenue = @"
                        SELECT ISNULL(SUM(ci.TotalPrice), 0)
                        FROM CartItems ci
                        INNER JOIN ParkingRecords pr ON ci.RecordId = pr.RecordId
                        WHERE pr.ExitTime IS NOT NULL 
                        AND MONTH(pr.ExitTime) = MONTH(GETDATE()) 
                        AND YEAR(pr.ExitTime) = YEAR(GETDATE())";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlMonthRevenue, con))
                    {
                        decimal monthRevenue = (decimal)cmd.ExecuteScalar();
                        DebugInfo += $"\n=== REVENUS DU MOIS ===\n";
                        DebugInfo += $"Résultat: {monthRevenue}\n";
                        DebugInfo += $"Mois/Année actuel: {DateTime.Now:MM/yyyy}\n";
                    }

                    // 6. Test simple - Somme de TOUS les CartItems
                    string sqlAllRevenue = @"
                        SELECT ISNULL(SUM(ci.TotalPrice), 0)
                        FROM CartItems ci
                        WHERE ci.TotalPrice > 0";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlAllRevenue, con))
                    {
                        decimal allRevenue = (decimal)cmd.ExecuteScalar();
                        DebugInfo += $"\n=== SOMME DE TOUS LES CARTITEMS ===\n";
                        DebugInfo += $"Résultat: {allRevenue}\n";
                    }
                }
            }
            catch (Exception ex)
            {
                DebugInfo += $"ERREUR: {ex.Message}";
            }

            return Page();
        }
    }
}