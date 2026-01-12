using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingSlots
{
    public class DeleteModel : PageModel
    {
        public ParkingSlotInfo ParkingSlotInfo = new ParkingSlotInfo();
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
            int slotId = int.Parse(Request.Form["SlotId"]);

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Vérifier si la place est utilisée dans ParkingRecords
                    string checkSql = "SELECT COUNT(*) FROM ParkingRecords WHERE SlotId = @SlotId AND ExitTime IS NULL";
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                    {
                        checkCmd.Parameters.AddWithValue("@SlotId", slotId);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Impossible de supprimer cette place car elle est actuellement occupée!";
                            OnGet();
                            return Page();
                        }
                    }

                    string sql = "DELETE FROM ParkingSlots WHERE SlotId=@id";

                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@id", slotId);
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

            return RedirectToPage("/ParkingSlots/ParkingSlots");
        }
    }
}
