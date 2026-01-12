using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Payment
{
    public class DebugModel : PageModel
    {
        private readonly IConfiguration _configuration;
        public string DebugInfo = "";

        public DebugModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                DebugInfo = "Utilisateur non connecté";
                return Page();
            }

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));
            
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    
                    DebugInfo += $"UserId: {userId}\n\n";

                    // 1. Vérifier les carts
                    string sqlCarts = "SELECT CartId, Status, CreatedAt FROM Carts WHERE UserId = @UserId ORDER BY CreatedAt DESC";
                    using (SqlCommand cmd = new SqlCommand(sqlCarts, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "=== CARTS ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"CartId: {reader.GetInt32(0)}, Status: {reader.GetString(1)}, CreatedAt: {reader.GetDateTime(2)}\n";
                            }
                        }
                    }

                    // 2. Vérifier les cart items pour tous les carts
                    string sqlItems = @"
                        SELECT c.CartId, c.Status, ci.CartItemId, ci.RecordId, ci.TotalPrice, ci.VehiclePlate, ci.SlotNumber
                        FROM Carts c
                        LEFT JOIN CartItems ci ON c.CartId = ci.CartId
                        WHERE c.UserId = @UserId
                        ORDER BY c.CartId, ci.CartItemId";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlItems, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "\n=== CART ITEMS ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"CartId: {reader.GetInt32(0)}, Status: {reader.GetString(1)}";
                                if (!reader.IsDBNull(2))
                                {
                                    DebugInfo += $", ItemId: {reader.GetInt32(2)}, RecordId: {reader.GetInt32(3)}, Price: {reader.GetDecimal(4)}, Plate: {reader.GetString(5)}, Slot: {reader.GetString(6)}";
                                }
                                else
                                {
                                    DebugInfo += ", NO ITEMS";
                                }
                                DebugInfo += "\n";
                            }
                        }
                    }

                    // 3. Vérifier les parking records actifs
                    string sqlRecords = @"
                        SELECT pr.RecordId, pr.VehicleId, pr.SlotId, pr.EntryTime, pr.ExitTime,
                               v.LicensePlate, ps.SlotNumber
                        FROM ParkingRecords pr
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE v.OwnerId = @UserId AND pr.ExitTime IS NULL
                        ORDER BY pr.EntryTime DESC";
                    
                    using (SqlCommand cmd = new SqlCommand(sqlRecords, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            DebugInfo += "\n=== PARKING RECORDS ACTIFS ===\n";
                            while (reader.Read())
                            {
                                DebugInfo += $"RecordId: {reader.GetInt32(0)}, VehicleId: {reader.GetInt32(1)}, SlotId: {reader.GetInt32(2)}, ";
                                DebugInfo += $"EntryTime: {reader.GetDateTime(3)}, Plate: {reader.GetString(5)}, Slot: {reader.GetString(6)}\n";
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
    }
}