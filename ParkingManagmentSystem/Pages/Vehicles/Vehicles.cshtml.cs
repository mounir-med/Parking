using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Vehicles
{
    public class VehiclesModel : PageModel
    {
        public List<VehicleInfo> ListVehicles = new List<VehicleInfo>();
        public string SuccessMessage = "";
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public VehiclesModel(IConfiguration configuration)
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
                // Récupérer les informations de l'utilisateur connecté
                string userIdStr = HttpContext.Session.GetString("UserId");
                string userRole = HttpContext.Session.GetString("RoleName");

                if (string.IsNullOrEmpty(userIdStr))
                {
                    return RedirectToPage("/Users/Login");
                }

                int currentUserId = int.Parse(userIdStr);
                bool isAdmin = userRole == "Admin";

                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    string sql;

                    // Si l'utilisateur est Admin, afficher tous les véhicules
                    // Sinon, afficher uniquement ses propres véhicules
                    if (isAdmin)
                    {
                        sql = @"SELECT v.VehicleId, v.LicensePlate, v.VehicleType, v.OwnerId, u.FullName 
                                FROM Vehicles v
                                INNER JOIN Users u ON v.OwnerId = u.UserId
                                ORDER BY v.VehicleId DESC";
                    }
                    else
                    {
                        sql = @"SELECT v.VehicleId, v.LicensePlate, v.VehicleType, v.OwnerId, u.FullName 
                                FROM Vehicles v
                                INNER JOIN Users u ON v.OwnerId = u.UserId
                                WHERE v.OwnerId = @UserId
                                ORDER BY v.VehicleId DESC";
                    }

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        if (!isAdmin)
                        {
                            cmd.Parameters.AddWithValue("@UserId", currentUserId);
                        }

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                VehicleInfo vehicle = new VehicleInfo
                                {
                                    VehicleId = reader.GetInt32(0),
                                    LicensePlate = reader.GetString(1),
                                    VehicleType = reader.GetString(2),
                                    OwnerId = reader.GetInt32(3),
                                    OwnerName = reader.GetString(4)
                                };
                                ListVehicles.Add(vehicle);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement des véhicules: " + ex.Message;
            }

            return Page();
        }
    }
}