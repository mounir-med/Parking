using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
//using ParkingManagmentSystem.Helpers;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Users
{
    public class CreateModel : PageModel
    {
        public UserInfo UserInfo = new UserInfo();
        public List<RoleInfo> RolesList = new List<RoleInfo>();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté et admin
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Account/Login");
            }

            if (HttpContext.Session.GetString("RoleName") != "Admin")
            {
                return RedirectToPage("/Index");
            }

            LoadRoles();
            return Page();
        }

        public IActionResult OnPost()
        {
            UserInfo.FullName = Request.Form["FullName"];
            UserInfo.Email = Request.Form["Email"];
            string password = Request.Form["Password"];
            string confirmPassword = Request.Form["ConfirmPassword"];
            UserInfo.RoleId = int.Parse(Request.Form["RoleId"]);

            if (string.IsNullOrEmpty(UserInfo.FullName) || string.IsNullOrEmpty(UserInfo.Email) ||
                string.IsNullOrEmpty(password) || UserInfo.RoleId == 0)
            {
                ErrorMessage = "Tous les champs sont obligatoires";
                LoadRoles();
                return Page();
            }

            if (password != confirmPassword)
            {
                ErrorMessage = "Les mots de passe ne correspondent pas";
                LoadRoles();
                return Page();
            }

            if (password.Length < 6)
            {
                ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères";
                LoadRoles();
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier si l'email existe déjà
                    string checkEmail = "SELECT COUNT(*) FROM Users WHERE Email = @Email";
                    using (SqlCommand checkCmd = new SqlCommand(checkEmail, con))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", UserInfo.Email);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Cet email est déjà utilisé";
                            LoadRoles();
                            return Page();
                        }
                    }

                    // Hacher le mot de passe
                    string passwordHash = PasswordHelper.HashPassword(password);

                    // Insérer le nouvel utilisateur
                    string sql = "INSERT INTO Users (FullName, Email, PasswordHash, RoleId) VALUES (@FullName, @Email, @PasswordHash, @RoleId)";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@FullName", UserInfo.FullName);
                        cmd.Parameters.AddWithValue("@Email", UserInfo.Email);
                        cmd.Parameters.AddWithValue("@PasswordHash", passwordHash);
                        cmd.Parameters.AddWithValue("@RoleId", UserInfo.RoleId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                LoadRoles();
                return Page();
            }

            return RedirectToPage("/Users/Users");
        }

        private void LoadRoles()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = "SELECT RoleId, RoleName FROM Roles";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                RoleInfo role = new RoleInfo
                                {
                                    RoleId = reader.GetInt32(0),
                                    RoleName = reader.GetString(1)
                                };
                                RolesList.Add(role);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des rôles: " + ex.Message;
            }
        }
    }
}