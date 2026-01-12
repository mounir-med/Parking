using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingSlots
{
    public class EditModel : PageModel
    {
        public ParkingSlotInfo ParkingSlotInfo = new ParkingSlotInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public EditModel(IConfiguration configuration)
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
                    string sql = "SELECT SlotId, SlotNumber, IsOccupied FROM ParkingSlots WHERE SlotId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                ParkingSlotInfo.SlotId = reader.GetInt32(0);
                                ParkingSlotInfo.SlotNumber = reader.GetString(1);
                                ParkingSlotInfo.IsOccupied = reader.GetBoolean(2);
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
            ParkingSlotInfo.SlotId = int.Parse(Request.Form["SlotId"]);
            ParkingSlotInfo.SlotNumber = Request.Form["SlotNumber"];
            ParkingSlotInfo.IsOccupied = Request.Form["IsOccupied"] == "true";

            if (string.IsNullOrEmpty(ParkingSlotInfo.SlotNumber))
            {
                ErrorMessage = "Le numéro de place est obligatoire";
                return Page();
            }

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier si le numéro existe déjà (pour un autre ID)
                    string checkSql = "SELECT COUNT(*) FROM ParkingSlots WHERE SlotNumber = @SlotNumber AND SlotId != @SlotId";
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                    {
                        checkCmd.Parameters.AddWithValue("@SlotNumber", ParkingSlotInfo.SlotNumber);
                        checkCmd.Parameters.AddWithValue("@SlotId", ParkingSlotInfo.SlotId);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Ce numéro de place existe déjà!";
                            return Page();
                        }
                    }

                    string sql = "UPDATE ParkingSlots SET SlotNumber=@SlotNumber, IsOccupied=@IsOccupied WHERE SlotId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@SlotNumber", ParkingSlotInfo.SlotNumber);
                        cmd.Parameters.AddWithValue("@IsOccupied", ParkingSlotInfo.IsOccupied);
                        cmd.Parameters.AddWithValue("@id", ParkingSlotInfo.SlotId);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur: " + ex.Message;
                return Page();
            }

            return RedirectToPage("/ParkingSlots/ParkingSlots");
        }
    }
}
