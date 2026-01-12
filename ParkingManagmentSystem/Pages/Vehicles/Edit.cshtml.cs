using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Vehicles
{
    public class EditModel : PageModel
    {
        public VehicleInfo VehicleInfo = new VehicleInfo();
        public List<UserInfo> UsersList = new List<UserInfo>();
        public string ErrorMessage = "";

        // Informations sur l'utilisateur connecté
        public bool IsAdmin = false;
        public int CurrentUserId = 0;
        public string CurrentUserName = "";

        private readonly IConfiguration _configuration;

        public EditModel(IConfiguration configuration)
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

            // Récupérer les informations de l'utilisateur connecté
            string userIdStr = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("RoleName");
            string userName = HttpContext.Session.GetString("FullName");

            CurrentUserId = int.Parse(userIdStr);
            CurrentUserName = userName ?? "";
            IsAdmin = userRole == "Admin";

            string id = Request.Query["id"];

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Récupérer le véhicule avec le nom du propriétaire
                    string sql = @"SELECT v.VehicleId, v.LicensePlate, v.VehicleType, v.OwnerId, u.FullName 
                                   FROM Vehicles v
                                   INNER JOIN Users u ON v.OwnerId = u.UserId
                                   WHERE v.VehicleId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                VehicleInfo.VehicleId = reader.GetInt32(0);
                                VehicleInfo.LicensePlate = reader.GetString(1);
                                VehicleInfo.VehicleType = reader.GetString(2);
                                VehicleInfo.OwnerId = reader.GetInt32(3);
                                VehicleInfo.OwnerName = reader.GetString(4);

                                // Vérifier si l'utilisateur a le droit de modifier ce véhicule
                                if (!IsAdmin && VehicleInfo.OwnerId != CurrentUserId)
                                {
                                    // Rediriger si l'utilisateur tente de modifier un véhicule qui ne lui appartient pas
                                    return RedirectToPage("/Vehicles/Vehicles");
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
            }

            // Charger la liste des utilisateurs uniquement si Admin
            if (IsAdmin)
            {
                LoadUsers();
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            // Récupérer les informations de l'utilisateur connecté
            string userIdStr = HttpContext.Session.GetString("UserId");
            string userRole = HttpContext.Session.GetString("RoleName");
            string userName = HttpContext.Session.GetString("FullName");

            CurrentUserId = int.Parse(userIdStr);
            CurrentUserName = userName ?? "";
            IsAdmin = userRole == "Admin";

            VehicleInfo.VehicleId = int.Parse(Request.Form["VehicleId"]);
            VehicleInfo.LicensePlate = Request.Form["LicensePlate"];
            VehicleInfo.VehicleType = Request.Form["VehicleType"];

            // Si User normal, garder son propre UserId
            // Si Admin, utiliser le OwnerId sélectionné
            if (IsAdmin)
            {
                VehicleInfo.OwnerId = int.Parse(Request.Form["OwnerId"]);
            }
            else
            {
                // Pour un utilisateur normal, on garde le propriétaire actuel (son ID)
                VehicleInfo.OwnerId = CurrentUserId;
            }

            if (string.IsNullOrEmpty(VehicleInfo.LicensePlate) ||
                string.IsNullOrEmpty(VehicleInfo.VehicleType) ||
                VehicleInfo.OwnerId == 0)
            {
                ErrorMessage = "Tous les champs sont obligatoires";
                if (IsAdmin)
                {
                    LoadUsers();
                }
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier que l'utilisateur a le droit de modifier ce véhicule
                    if (!IsAdmin)
                    {
                        string checkSql = "SELECT OwnerId FROM Vehicles WHERE VehicleId=@id";
                        using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                        {
                            checkCmd.Parameters.AddWithValue("@id", VehicleInfo.VehicleId);
                            object result = checkCmd.ExecuteScalar();
                            if (result != null && (int)result != CurrentUserId)
                            {
                                ErrorMessage = "Vous n'avez pas le droit de modifier ce véhicule";
                                return Page();
                            }
                        }
                    }

                    string sql = "UPDATE Vehicles SET LicensePlate=@LicensePlate, VehicleType=@VehicleType, OwnerId=@OwnerId WHERE VehicleId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@LicensePlate", VehicleInfo.LicensePlate);
                        cmd.Parameters.AddWithValue("@VehicleType", VehicleInfo.VehicleType);
                        cmd.Parameters.AddWithValue("@OwnerId", VehicleInfo.OwnerId);
                        cmd.Parameters.AddWithValue("@id", VehicleInfo.VehicleId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                if (IsAdmin)
                {
                    LoadUsers();
                }
                return Page();
            }

            return RedirectToPage("/Vehicles/Vehicles");
        }

        private void LoadUsers()
        {
            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = "SELECT UserId, FullName FROM Users ORDER BY FullName";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                UserInfo user = new UserInfo
                                {
                                    UserId = reader.GetInt32(0),
                                    FullName = reader.GetString(1)
                                };
                                UsersList.Add(user);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des utilisateurs: " + ex.Message;
            }
        }
    }
}