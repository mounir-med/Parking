using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Cart
{
    public class RemoveItemModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public RemoveItemModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // Accepter les requêtes GET et POST
        public IActionResult OnGet(int id)
        {
            return RemoveCartItem(id);
        }

        public IActionResult OnPost(int id)
        {
            return RemoveCartItem(id);
        }

        private IActionResult RemoveCartItem(int id)
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return new JsonResult(new { success = false, message = "Non connecté" });
            }

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier que l'article appartient bien à l'utilisateur
                    string checkSql = @"SELECT COUNT(*) 
                                       FROM CartItems ci
                                       INNER JOIN Carts c ON ci.CartId = c.CartId
                                       WHERE ci.CartItemId = @CartItemId AND c.UserId = @UserId";

                    using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                    {
                        checkCmd.Parameters.AddWithValue("@CartItemId", id);
                        checkCmd.Parameters.AddWithValue("@UserId", userId);

                        object result = checkCmd.ExecuteScalar();
                        int count = result != null ? Convert.ToInt32(result) : 0;

                        if (count == 0)
                        {
                            return new JsonResult(new { success = false, message = "Article non trouvé ou non autorisé" });
                        }
                    }

                    // Supprimer l'article
                    string deleteSql = "DELETE FROM CartItems WHERE CartItemId = @CartItemId";
                    using (SqlCommand deleteCmd = new SqlCommand(deleteSql, con))
                    {
                        deleteCmd.Parameters.AddWithValue("@CartItemId", id);
                        int rowsAffected = deleteCmd.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return new JsonResult(new { success = true, message = "Article retiré avec succès" });
                        }
                        else
                        {
                            return new JsonResult(new { success = false, message = "Aucun article supprimé" });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return new JsonResult(new { success = false, message = "Erreur: " + ex.Message });
            }
        }
    }
}