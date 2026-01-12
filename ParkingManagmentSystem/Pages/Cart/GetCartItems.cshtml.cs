using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace ParkingManagmentSystem.Pages.Cart
{
    public class GetCartItemsModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public GetCartItemsModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return new JsonResult(new { success = false, message = "Non connecté" });
            }

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));
            var cartData = new
            {
                items = GetCartItems(userId),
                totalAmount = CalculateTotalAmount(userId)
            };

            return new JsonResult(cartData);
        }

        private List<object> GetCartItems(int userId)
        {
            var items = new List<object>();

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    string sql = @"SELECT ci.CartItemId, ci.RecordId, ci.VehiclePlate, ci.SlotNumber, 
                                         ci.EntryTime, ci.ExitTime, ci.UnitPrice, ci.TotalPrice
                                  FROM CartItems ci
                                  INNER JOIN Carts c ON ci.CartId = c.CartId
                                  WHERE c.UserId = @UserId AND c.Status = 'Pending'
                                  ORDER BY ci.EntryTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                items.Add(new
                                {
                                    cartItemId = reader.GetInt32(0),
                                    recordId = reader.GetInt32(1),
                                    vehiclePlate = reader.GetString(2),
                                    slotNumber = reader.GetString(3),
                                    entryTime = reader.GetDateTime(4).ToString("dd/MM/yyyy HH:mm"),
                                    exitTime = reader.IsDBNull(5) ? null : reader.GetDateTime(5).ToString("dd/MM/yyyy HH:mm"),
                                    unitPrice = reader.GetDecimal(6),
                                    totalPrice = reader.GetDecimal(7)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur: {ex.Message}");
            }

            return items;
        }

        private decimal CalculateTotalAmount(int userId)
        {
            decimal total = 0;

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    string sql = @"SELECT ISNULL(SUM(ci.TotalPrice), 0)
                                  FROM CartItems ci
                                  INNER JOIN Carts c ON ci.CartId = c.CartId
                                  WHERE c.UserId = @UserId AND c.Status = 'Pending'";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        total = (decimal)cmd.ExecuteScalar();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erreur: {ex.Message}");
            }

            return total;
        }
    }
}