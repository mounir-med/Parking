using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Vehicles
{
    public class CreateModel : PageModel
    {
        public VehicleInfo VehicleInfo = new VehicleInfo();
        public List<UserInfo> UsersList = new List<UserInfo>();
        public string ErrorMessage = "";

        // Informations sur l'utilisateur connecté
        public bool IsAdmin = false;
        public int CurrentUserId = 0;
        public string CurrentUserName = "";

        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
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

            VehicleInfo.LicensePlate = Request.Form["LicensePlate"];
            VehicleInfo.VehicleType = Request.Form["VehicleType"];

            // Si User normal, utiliser son propre UserId
            // Si Admin, utiliser le OwnerId sélectionné
            if (IsAdmin)
            {
                VehicleInfo.OwnerId = int.Parse(Request.Form["OwnerId"]);
            }
            else
            {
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
                    string sql = "INSERT INTO Vehicles (LicensePlate, VehicleType, OwnerId) VALUES (@LicensePlate, @VehicleType, @OwnerId)";
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@LicensePlate", VehicleInfo.LicensePlate);
                        cmd.Parameters.AddWithValue("@VehicleType", VehicleInfo.VehicleType);
                        cmd.Parameters.AddWithValue("@OwnerId", VehicleInfo.OwnerId);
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

    public class UserInfo
    {
        public int UserId { get; set; }
        public string FullName { get; set; }
    }
}