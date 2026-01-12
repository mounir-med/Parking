using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Controllers
{
    [Route("[controller]")]
    public class CartController : Controller
    {
        private readonly IConfiguration _configuration;

        public CartController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("GetCartItems")]
        public IActionResult GetCartItems()
        {
            try
            {
                // Vérifier si l'utilisateur est connecté
                if (HttpContext.Session.GetString("UserId") == null)
                {
                    return Json(new { success = false, message = "Non connecté" });
                }

                int userId = int.Parse(HttpContext.Session.GetString("UserId"));

                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Récupérer le panier actif
                    string sqlCart = "SELECT CartId FROM Carts WHERE UserId = @UserId AND Status = 'Pending'";
                    SqlCommand cmdCart = new SqlCommand(sqlCart, con);
                    cmdCart.Parameters.AddWithValue("@UserId", userId);
                    object cartResult = cmdCart.ExecuteScalar();

                    if (cartResult == null)
                    {
                        return Json(new { items = new List<object>(), totalAmount = 0 });
                    }

                    int cartId = (int)cartResult;

                    // Récupérer les items
                    string sqlItems = @"
                        SELECT ci.CartItemId, ci.TotalPrice,
                               v.LicensePlate, ps.SlotNumber, pr.EntryTime
                        FROM CartItems ci
                        INNER JOIN ParkingRecords pr ON ci.RecordId = pr.RecordId
                        INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                        INNER JOIN ParkingSlots ps ON pr.SlotId = ps.SlotId
                        WHERE ci.CartId = @CartId";

                    SqlCommand cmdItems = new SqlCommand(sqlItems, con);
                    cmdItems.Parameters.AddWithValue("@CartId", cartId);

                    var items = new List<object>();
                    decimal totalAmount = 0;

                    using (SqlDataReader reader = cmdItems.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            decimal price = reader.GetDecimal(1);
                            totalAmount += price;

                            items.Add(new
                            {
                                cartItemId = reader.GetInt32(0),
                                totalPrice = price,
                                vehiclePlate = reader.GetString(2),
                                slotNumber = reader.GetString(3),
                                entryTime = reader.GetDateTime(4).ToString("dd/MM/yyyy HH:mm")
                            });
                        }
                    }

                    return Json(new { items, totalAmount });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("RemoveItem")]
        public IActionResult RemoveItem(int id)
        {
            try
            {
                // Vérifier si l'utilisateur est connecté
                if (HttpContext.Session.GetString("UserId") == null)
                {
                    return Json(new { success = false, message = "Non connecté" });
                }

                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    string sql = "DELETE FROM CartItems WHERE CartItemId = @CartItemId";
                    SqlCommand cmd = new SqlCommand(sql, con);
                    cmd.Parameters.AddWithValue("@CartItemId", id);

                    int rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected > 0)
                    {
                        return Json(new { success = true, message = "Article retiré" });
                    }
                    else
                    {
                        return Json(new { success = false, message = "Article non trouvé" });
                    }
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("Debug")]
        public IActionResult Debug()
        {
            try
            {
                if (HttpContext.Session.GetString("UserId") == null)
                {
                    return Json(new { error = "Non connecté" });
                }

                int userId = int.Parse(HttpContext.Session.GetString("UserId"));

                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier les carts
                    string sqlCarts = "SELECT CartId, Status FROM Carts WHERE UserId = @UserId";
                    SqlCommand cmdCarts = new SqlCommand(sqlCarts, con);
                    cmdCarts.Parameters.AddWithValue("@UserId", userId);

                    var carts = new List<object>();
                    using (SqlDataReader reader = cmdCarts.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            carts.Add(new
                            {
                                cartId = reader.GetInt32(0),
                                status = reader.GetString(1)
                            });
                        }
                    }

                    // Compter les items
                    string sqlCount = @"
                        SELECT COUNT(*) 
                        FROM CartItems ci
                        INNER JOIN Carts c ON ci.CartId = c.CartId
                        WHERE c.UserId = @UserId AND c.Status = 'Pending'";

                    SqlCommand cmdCount = new SqlCommand(sqlCount, con);
                    cmdCount.Parameters.AddWithValue("@UserId", userId);
                    int itemsCount = (int)cmdCount.ExecuteScalar();

                    return Json(new
                    {
                        userId = userId,
                        carts = carts,
                        itemsInPendingCart = itemsCount
                    });
                }
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message });
            }
        }
    }
}