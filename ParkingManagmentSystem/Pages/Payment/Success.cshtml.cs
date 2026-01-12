using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ParkingManagmentSystem.Pages.Payment
{
    public class SuccessModel : PageModel
    {
        public string PaymentAmount { get; set; } = "0.00";
        public string PaymentMethod { get; set; } = "";
        public string ItemsCount { get; set; } = "0";
        public DateTime PaymentDate { get; set; } = DateTime.Now;
        public string ErrorMessage = "";

        public IActionResult OnGet()
        {
            // Vérifier si l'utilisateur est connecté
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            // Récupérer les données du paiement depuis TempData
            if (TempData["PaymentSuccess"] != null)
            {
                PaymentAmount = TempData["PaymentAmount"]?.ToString() ?? "0.00";
                PaymentMethod = TempData["PaymentMethod"]?.ToString() ?? "";
                ItemsCount = TempData["ItemsCount"]?.ToString() ?? "0";
                PaymentDate = DateTime.Now;
            }
            else
            {
                ErrorMessage = "Aucune information de paiement trouvée.";
            }

            return Page();
        }
    }
}