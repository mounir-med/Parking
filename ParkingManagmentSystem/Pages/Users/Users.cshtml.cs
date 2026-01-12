using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Users
{
    public class UsersModel : PageModel
    {
        public List<UserInfo> ListUsers = new List<UserInfo>();
        public string SuccessMessage = "";
        public string ErrorMessage = "";

        // Statistiques
        public int TotalUsers = 0;
        public int AdminCount = 0;
        public int UserCount = 0;

        private readonly IConfiguration _configuration;

        public UsersModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = @"SELECT u.UserId, u.FullName, u.Email, u.PasswordHash, u.RoleId, r.RoleName, u.CreatedAt 
                                   FROM Users u
                                   INNER JOIN Roles r ON u.RoleId = r.RoleId
                                   ORDER BY u.CreatedAt DESC";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserInfo user = new UserInfo
                                {
                                    UserId = reader.GetInt32(0),
                                    FullName = reader.GetString(1),
                                    Email = reader.GetString(2),
                                    PasswordHash = reader.GetString(3),
                                    RoleId = reader.GetInt32(4),
                                    RoleName = reader.GetString(5),
                                    CreatedAt = reader.GetDateTime(6)
                                };
                                ListUsers.Add(user);
                            }
                        }
                    }
                }

                // Calculer les statistiques
                TotalUsers = ListUsers.Count;
                AdminCount = ListUsers.Count(u => u.RoleName == "Admin");
                UserCount = ListUsers.Count(u => u.RoleName == "User");
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des utilisateurs: " + ex.Message;
            }

            return Page();
        }
    }
}
