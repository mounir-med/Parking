using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Users
{
    public class DeleteModel : PageModel
    {
        public UserInfo UserInfo = new UserInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public DeleteModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté et admin
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            if (HttpContext.Session.GetString("RoleName") != "Admin")
            {
                return RedirectToPage("/Index");
            }

            string id = Request.Query["id"];

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = @"SELECT u.UserId, u.FullName, u.Email, u.PasswordHash, u.RoleId, r.RoleName, u.CreatedAt 
                                   FROM Users u
                                   INNER JOIN Roles r ON u.RoleId = r.RoleId
                                   WHERE u.UserId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                UserInfo.UserId = reader.GetInt32(0);
                                UserInfo.FullName = reader.GetString(1);
                                UserInfo.Email = reader.GetString(2);
                                UserInfo.PasswordHash = reader.GetString(3);
                                UserInfo.RoleId = reader.GetInt32(4);
                                UserInfo.RoleName = reader.GetString(5);
                                UserInfo.CreatedAt = reader.GetDateTime(6);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            int userId = int.Parse(Request.Form["UserId"]);

            // Empêcher la suppression de son propre compte
            if (HttpContext.Session.GetString("UserId") == userId.ToString())
            {
                ErrorMessage = "Vous ne pouvez pas supprimer votre propre compte!";
                OnGet();
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Supprimer d'abord les véhicules de l'utilisateur
                    // (car ils ont une clé étrangère vers Users)
                    string deleteVehicles = "DELETE FROM Vehicles WHERE OwnerId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(deleteVehicles, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.ExecuteNonQuery();
                    }

                    // Supprimer l'utilisateur
                    string sql = "DELETE FROM Users WHERE UserId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", userId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                OnGet();
                return Page();
            }

            return RedirectToPage("/Users/Users");
        }
    }
}