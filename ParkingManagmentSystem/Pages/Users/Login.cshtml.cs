using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Users
{
    public class LoginModel : PageModel
    {
        public string ErrorMessage = "";
        public string SuccessMessage = "";

        private readonly IConfiguration _configuration;

        public LoginModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            // Vérifier si l'utilisateur est déjà connecté
            if (HttpContext.Session.GetString("UserId") != null)
            {
                Response.Redirect("/Index");
            }
        }

        public IActionResult OnPost()
        {
            string email = Request.Form["Email"];
            string password = Request.Form["Password"];

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ErrorMessage = "Tous les champs sont obligatoires";
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Récupérer l'utilisateur et son rôle
                    string sql = @"SELECT u.UserId, u.FullName, u.Email, u.PasswordHash, u.RoleId, r.RoleName 
                                   FROM Users u
                                   INNER JOIN Roles r ON u.RoleId = r.RoleId
                                   WHERE u.Email = @Email";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@Email", email);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string storedHash = reader.GetString(3);

                                // Vérifier le mot de passe
                                if (PasswordHelper.VerifyPassword(password, storedHash))
                                {
                                    // Authentification réussie - Créer la session
                                    HttpContext.Session.SetString("UserId", reader.GetInt32(0).ToString());
                                    HttpContext.Session.SetString("FullName", reader.GetString(1));
                                    HttpContext.Session.SetString("Email", reader.GetString(2));
                                    HttpContext.Session.SetString("RoleId", reader.GetInt32(4).ToString());
                                    HttpContext.Session.SetString("RoleName", reader.GetString(5));

                                    return RedirectToPage("/Index");
                                }
                                else
                                {
                                    ErrorMessage = "Email ou mot de passe incorrect";
                                }
                            }
                            else
                            {
                                ErrorMessage = "Email ou mot de passe incorrect";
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
    }
}