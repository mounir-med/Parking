using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ParkingManagmentSystem.Pages.Payment
{
    public class ConfirmationModel : PageModel
    {
        public int PaymentId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentMethod { get; set; }
        public string Status { get; set; }
        public int ItemsCount { get; set; }
        public string ErrorMessage = "";

        private readonly IConfiguration _configuration;

        public ConfirmationModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet(int id)
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            PaymentId = id;

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // Récupérer les détails du paiement
                    string sqlPayment = @"
                        SELECT Amount, PaymentDate, PaymentMethod, Status
                        FROM Payments
                        WHERE PaymentId = @PaymentId";

                    using (SqlCommand cmd = new SqlCommand(sqlPayment, con))
                    {
                        cmd.Parameters.AddWithValue("@PaymentId", PaymentId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                Amount = reader.GetDecimal(0);
                                PaymentDate = reader.GetDateTime(1);
                                PaymentMethod = reader.GetString(2);
                                Status = reader.GetString(3);
                            }
                            else
                            {
                                ErrorMessage = "Paiement introuvable.";
                                return Page();
                            }
                        }
                    }

                    // Compter le nombre d'items (optionnel - si vous gardez un historique)
                    // Pour l'instant, on peut simplement afficher une valeur par défaut
                    ItemsCount = 1;
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement de la confirmation: " + ex.Message;
            }

            return Page();
        }
    }
}