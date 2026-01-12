using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.ParkingSlots
{
    public class CreateModel : PageModel
    {
        public ParkingSlotInfo ParkingSlotInfo = new ParkingSlotInfo();
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public CreateModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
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

                    // Vérifier si le numéro existe déjà
                    string checkSql = "SELECT COUNT(*) FROM ParkingSlots WHERE SlotNumber = @SlotNumber";
                    using (SqlCommand checkCmd = new SqlCommand(checkSql, con))
                    {
                        checkCmd.Parameters.AddWithValue("@SlotNumber", ParkingSlotInfo.SlotNumber);
                        int count = (int)checkCmd.ExecuteScalar();

                        if (count > 0)
                        {
                            ErrorMessage = "Ce numéro de place existe déjà!";
                            return Page();
                        }
                    }

                    // Insérer la nouvelle place
                    string sql = "INSERT INTO ParkingSlots (SlotNumber, IsOccupied) VALUES (@SlotNumber, @IsOccupied)";
                    using (SqlCommand cmd = new SqlCommand(sql, con))
                    {
                        cmd.Parameters.AddWithValue("@SlotNumber", ParkingSlotInfo.SlotNumber);
                        cmd.Parameters.AddWithValue("@IsOccupied", ParkingSlotInfo.IsOccupied);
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
