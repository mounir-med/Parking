using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Vehicles
{
    public class DeleteModel : PageModel
    {
        public VehicleInfo VehicleInfo = new VehicleInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public DeleteModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            string id = Request.Query["id"];

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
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
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
            }
        }

        public IActionResult OnPost()
        {
            int vehicleId = int.Parse(Request.Form["VehicleId"]);

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    string sql = "DELETE FROM Vehicles WHERE VehicleId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", vehicleId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                return Page();
            }

            return RedirectToPage("/Vehicles/Vehicles");
        }
    }
}
