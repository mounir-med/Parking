using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
//using ParkingManagmentSystem.Helpers;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Users
{
    public class ProfileModel : PageModel
    {
        public UserInfo UserInfo = new UserInfo();
        public string SuccessMessage = "";
        public string ErrorMessage = "";
        public int VehicleCount = 0;
        public int ActiveParkingCount = 0;

        private readonly IConfiguration _configuration;

        public ProfileModel(IConfiguration configuration)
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

            LoadUserProfile();
            LoadUserStatistics();
            return Page();
        }

        public IActionResult OnPost()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            int userId = int.Parse(HttpContext.Session.GetString("UserId"));
            string fullName = Request.Form["FullName"];
            string email = Request.Form["Email"];
            string currentPassword = Request.Form["CurrentPassword"];
            string newPassword = Request.Form["NewPassword"];
            string confirmPassword = Request.Form["ConfirmPassword"];

            if (string.IsNullOrEmpty(fullName) || string.IsNullOrEmpty(email))
            {
                ErrorMessage = "Le nom et l'email sont obligatoires";
                LoadUserProfile();
                LoadUserStatistics();
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier si l'email existe déjà (pour un autre utilisateur)
                    string checkEmail = "SELECT COUNT(*) FROM Users WHERE Email = @Email AND UserId != @UserId";
                    using (SqlCommand checkCmd = new SqlCommand(checkEmail, con))
                    {
                        checkCmd.Parameters.AddWithValue("@Email", email);
                        checkCmd.Parameters.AddWithValue("@UserId", userId);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Cet email est déjà utilisé par un autre utilisateur";
                            LoadUserProfile();
                            LoadUserStatistics();
                            return Page();
                        }
                    }

                    // Si l'utilisateur veut changer le mot de passe
                    if (!string.IsNullOrEmpty(currentPassword) || !string.IsNullOrEmpty(newPassword))
                    {
                        // Vérifier que tous les champs sont remplis
                        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword) || string.IsNullOrEmpty(confirmPassword))
                        {
                            ErrorMessage = "Pour changer le mot de passe, tous les champs de mot de passe doivent être remplis";
                            LoadUserProfile();
                            LoadUserStatistics();
                            return Page();
                        }

                        // Vérifier que les nouveaux mots de passe correspondent
                        if (newPassword != confirmPassword)
                        {
                            ErrorMessage = "Les nouveaux mots de passe ne correspondent pas";
                            LoadUserProfile();
                            LoadUserStatistics();
                            return Page();
                        }

                        if (newPassword.Length < 6)
                        {
                            ErrorMessage = "Le nouveau mot de passe doit contenir au moins 6 caractères";
                            LoadUserProfile();
                            LoadUserStatistics();
                            return Page();
                        }

                        // Vérifier le mot de passe actuel
                        string getSql = "SELECT PasswordHash FROM Users WHERE UserId = @UserId";
                        string storedHash = "";

                        using (SqlCommand getCmd = new SqlCommand(getSql, con))
                        {
                            getCmd.Parameters.AddWithValue("@UserId", userId);
                            storedHash = getCmd.ExecuteScalar()?.ToString();
                        }

                        if (!PasswordHelper.VerifyPassword(currentPassword, storedHash))
                        {
                            ErrorMessage = "Le mot de passe actuel est incorrect";
                            LoadUserProfile();
                            LoadUserStatistics();
                            return Page();
                        }

                        // Mettre à jour avec le nouveau mot de passe
                        string newPasswordHash = PasswordHelper.HashPassword(newPassword);
                        string updateSql = "UPDATE Users SET FullName=@FullName, Email=@Email, PasswordHash=@PasswordHash WHERE UserId=@UserId";

                        using (SqlCommand cmd = new SqlCommand(updateSql, con))
                        {
                            cmd.Parameters.AddWithValue("@FullName", fullName);
                            cmd.Parameters.AddWithValue("@Email", email);
                            cmd.Parameters.AddWithValue("@PasswordHash", newPasswordHash);
                            cmd.Parameters.AddWithValue("@UserId", userId);
                            cmd.ExecuteNonQuery();
                        }

                        SuccessMessage = "Profil et mot de passe mis à jour avec succès!";
                    }
                    else
                    {
                        // Mettre à jour sans changer le mot de passe
                        string updateSql = "UPDATE Users SET FullName=@FullName, Email=@Email WHERE UserId=@UserId";

                        using (SqlCommand cmd = new SqlCommand(updateSql, con))
                        {
                            cmd.Parameters.AddWithValue("@FullName", fullName);
                            cmd.Parameters.AddWithValue("@Email", email);
                            cmd.Parameters.AddWithValue("@UserId", userId);
                            cmd.ExecuteNonQuery();
                        }

                        SuccessMessage = "Profil mis à jour avec succès!";
                    }

                    // Mettre à jour la session
                    HttpContext.Session.SetString("FullName", fullName);
                    HttpContext.Session.SetString("Email", email);
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                LoadUserProfile();
                LoadUserStatistics();
                return Page();
            }

            LoadUserProfile();
            LoadUserStatistics();
            return Page();
        }

        private void LoadUserProfile()
        {
            try
            {
                int userId = int.Parse(HttpContext.Session.GetString("UserId"));
                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = @"SELECT u.UserId, u.FullName, u.Email, u.PasswordHash, u.RoleId, r.RoleName, u.CreatedAt 
                                   FROM Users u
                                   INNER JOIN Roles r ON u.RoleId = r.RoleId
                                   WHERE u.UserId=@UserId";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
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
                ErrorMessage = "Erreur lors du chargement du profil: " + ex.Message;
            }
        }

        private void LoadUserStatistics()
        {
            try
            {
                int userId = int.Parse(HttpContext.Session.GetString("UserId"));
                string connectionString = _configuration.GetConnectionString("DefaultConnection");

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Compter les véhicules de l'utilisateur
                    string vehicleSql = "SELECT COUNT(*) FROM Vehicles WHERE OwnerId = @UserId";
                    using (SqlCommand cmd = new SqlCommand(vehicleSql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        VehicleCount = (int)cmd.ExecuteScalar();
                    }

                    // Compter les stationnements actifs
                    string parkingSql = @"SELECT COUNT(*) FROM ParkingRecords pr
                                         INNER JOIN Vehicles v ON pr.VehicleId = v.VehicleId
                                         WHERE v.OwnerId = @UserId AND pr.ExitTime IS NULL";
                    using (SqlCommand cmd = new SqlCommand(parkingSql, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        ActiveParkingCount = (int)cmd.ExecuteScalar();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des statistiques: " + ex.Message;
            }
        }
    }
}
