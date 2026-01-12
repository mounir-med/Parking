using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ParkingManagmentSystem.Pages.Users
{
    public class LogoutModel : PageModel
    {
        public IActionResult OnGet()
        {
            // Supprimer toutes les données de session
            HttpContext.Session.Clear();

            // Rediriger vers la page de connexion
            return RedirectToPage("/Users/Login");
        }
    }
}