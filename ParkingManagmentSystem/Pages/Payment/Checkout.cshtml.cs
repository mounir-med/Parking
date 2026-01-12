using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;
using ParkingManagmentSystem.Models;

namespace ParkingManagmentSystem.Pages.Payment
{
    public class CheckoutModel : PageModel
    {
        public List<CartItemInfo> CartItems = new List<CartItemInfo>();
        public decimal TotalAmount = 0;
        public string ErrorMessage = "";
        public int CurrentUserId = 0;
        public int CartId = 0;

        [BindProperty]
        public string PaymentMethod { get; set; }

        private readonly IConfiguration _configuration;

        public CheckoutModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IActionResult OnGet()
        {
            // V�rifier si l'utilisateur est connect�
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            string userIdStr = HttpContext.Session.GetString("UserId");
            CurrentUserId = int.Parse(userIdStr);

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    // R�cup�rer le panier actif qui contient des articles
                    string sqlCart = @"SELECT TOP 1 c.CartId 
                                      FROM Carts c 
                                      INNER JOIN CartItems ci ON c.CartId = ci.CartId 
                                      WHERE c.UserId = @UserId AND c.Status = 'Pending'
                                      ORDER BY c.CreatedAt DESC";
                    using (SqlCommand cmd = new SqlCommand(sqlCart, con))
                    {
                        cmd.Parameters.AddWithValue("@UserId", CurrentUserId);
                        object result = cmd.ExecuteScalar();

                        if (result == null)
                        {
                            // DEBUG: V�rifier s'il y a des carts pour cet utilisateur
                            string sqlDebug = "SELECT COUNT(*) FROM Carts WHERE UserId = @UserId";
                            SqlCommand cmdDebug = new SqlCommand(sqlDebug, con);
                            cmdDebug.Parameters.AddWithValue("@UserId", CurrentUserId);
                            int cartCount = (int)cmdDebug.ExecuteScalar();

                            ErrorMessage = $"Aucun panier avec des articles trouvé. Paniers totaux: {cartCount}";
                            return Page();
                        }

                        CartId = (int)result;
                    }

                    // Récupérer les articles du panier - utiliser la structure simple comme GetCartItems
                    string sqlItems = @"
                        SELECT ci.CartItemId, ci.RecordId, ci.VehiclePlate, ci.SlotNumber, 
                               ci.EntryTime, ci.TotalPrice
                        FROM CartItems ci
                        WHERE ci.CartId = @CartId
                        ORDER BY ci.EntryTime DESC";

                    using (SqlCommand cmd = new SqlCommand(sqlItems, con))
                    {
                        cmd.Parameters.AddWithValue("@CartId", CartId);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                CartItemInfo item = new CartItemInfo
                                {
                                    CartItemId = reader.GetInt32(0),
                                    RecordId = reader.GetInt32(1),
                                    LicensePlate = reader.GetString(2),
                                    SlotNumber = reader.GetString(3),
                                    EntryTime = reader.GetDateTime(4),
                                    TotalPrice = reader.GetDecimal(5),
                                    VehicleType = "Auto", // Valeur par défaut
                                    VehicleId = 0, // Sera récupéré plus tard si nécessaire
                                    SlotId = 0 // Sera récupéré plus tard si nécessaire
                                };

                                // Calculer la durée
                                TimeSpan duration = DateTime.Now - item.EntryTime;
                                item.Duration = $"{(int)duration.TotalHours}h {duration.Minutes}m";

                                CartItems.Add(item);
                                TotalAmount += item.TotalPrice;
                            }
                        }
                    }
                }

                if (CartItems.Count == 0)
                {
                    ErrorMessage = "Votre panier est vide.";
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = "Erreur lors du chargement du panier: " + ex.Message;
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            // V�rifier si l'utilisateur est connect�
            if (HttpContext.Session.GetString("UserId") == null)
            {
                return RedirectToPage("/Users/Login");
            }

            string userIdStr = HttpContext.Session.GetString("UserId");
            CurrentUserId = int.Parse(userIdStr);

            // Valider la m�thode de paiement
            if (string.IsNullOrEmpty(PaymentMethod))
            {
                ErrorMessage = "Veuillez s�lectionner une m�thode de paiement.";
                OnGet(); // Recharger les donn�es
                return Page();
            }

            // Validation supplémentaire - ne pas recharger les données pour éviter les conflits
            // Le panier sera vérifié dans la transaction SQL

            try
            {
                string connectionString = _configuration.GetConnectionString("DefaultConnection");
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    SqlTransaction transaction = con.BeginTransaction();

                    try
                    {
                        // 1. Récupérer le panier actif qui contient des articles et vérifier son statut
                        string sqlCart = @"SELECT TOP 1 c.CartId, c.Status 
                                          FROM Carts c 
                                          INNER JOIN CartItems ci ON c.CartId = ci.CartId 
                                          WHERE c.UserId = @UserId AND c.Status = 'Pending'
                                          ORDER BY c.CreatedAt DESC";
                        SqlCommand cmdCart = new SqlCommand(sqlCart, con, transaction);
                        cmdCart.Parameters.AddWithValue("@UserId", CurrentUserId);
                        
                        using (SqlDataReader cartReader = cmdCart.ExecuteReader())
                        {
                            if (!cartReader.Read())
                            {
                                throw new Exception("Aucun panier avec des articles trouvé.");
                            }

                            int cartId = cartReader.GetInt32(0);
                            string cartStatus = cartReader.GetString(1);

                            // Vérification supplémentaire contre les doubles paiements
                            if (cartStatus != "Pending")
                            {
                                throw new Exception("Ce panier a déjà été traité.");
                            }

                            cartReader.Close();

                            // 2. Récupérer tous les items du panier et calculer le total
                            string sqlItems = @"
                                SELECT ci.CartItemId, ci.RecordId, ci.TotalPrice, pr.SlotId
                                FROM CartItems ci
                                INNER JOIN ParkingRecords pr ON ci.RecordId = pr.RecordId
                                WHERE ci.CartId = @CartId";

                            SqlCommand cmdItems = new SqlCommand(sqlItems, con, transaction);
                            cmdItems.Parameters.AddWithValue("@CartId", cartId);

                            List<(int CartItemId, int RecordId, decimal TotalPrice, int SlotId)> items =
                                new List<(int, int, decimal, int)>();
                            decimal totalAmount = 0;

                            using (SqlDataReader reader = cmdItems.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    int cartItemId = reader.GetInt32(0);
                                    int recordId = reader.GetInt32(1);
                                    decimal price = reader.GetDecimal(2);
                                    int slotId = reader.GetInt32(3);

                                    items.Add((cartItemId, recordId, price, slotId));
                                    totalAmount += price;
                                }
                            }

                            if (items.Count == 0)
                            {
                                throw new Exception("Le panier est vide.");
                            }

                            // Vérifier que le montant calculé est valide
                            if (totalAmount <= 0)
                            {
                                throw new Exception("Le montant total doit être supérieur à zéro.");
                            }

                            // 3. Marquer les enregistrements comme payés (sans table Payments)
                            // Au lieu de créer un paiement, on va directement traiter les items

                            // 4. Traiter chaque item du panier
                            foreach (var item in items)
                            {
                                // Mettre à jour le ParkingRecord avec l'heure de sortie
                                string sqlUpdateRecord = @"
                                    UPDATE ParkingRecords 
                                    SET ExitTime = @ExitTime 
                                    WHERE RecordId = @RecordId";

                                SqlCommand cmdUpdateRecord = new SqlCommand(sqlUpdateRecord, con, transaction);
                                cmdUpdateRecord.Parameters.AddWithValue("@ExitTime", DateTime.Now);
                                cmdUpdateRecord.Parameters.AddWithValue("@RecordId", item.RecordId);
                                cmdUpdateRecord.ExecuteNonQuery();

                                // Libérer la place de parking
                                string sqlUpdateSlot = @"
                                    UPDATE ParkingSlots 
                                    SET IsOccupied = 0 
                                    WHERE SlotId = @SlotId";

                                SqlCommand cmdUpdateSlot = new SqlCommand(sqlUpdateSlot, con, transaction);
                                cmdUpdateSlot.Parameters.AddWithValue("@SlotId", item.SlotId);
                                cmdUpdateSlot.ExecuteNonQuery();
                            }

                            // 5. Supprimer les items du panier
                            string sqlDeleteItems = "DELETE FROM CartItems WHERE CartId = @CartId";
                            SqlCommand cmdDeleteItems = new SqlCommand(sqlDeleteItems, con, transaction);
                            cmdDeleteItems.Parameters.AddWithValue("@CartId", cartId);
                            cmdDeleteItems.ExecuteNonQuery();

                            string sqlUpdateCart = @"
                                UPDATE Carts 
                                SET Status = 'Completed', TotalAmount = @TotalAmount 
                                WHERE CartId = @CartId";

                            SqlCommand cmdUpdateCart = new SqlCommand(sqlUpdateCart, con, transaction);
                            cmdUpdateCart.Parameters.AddWithValue("@CartId", cartId);
                            cmdUpdateCart.Parameters.AddWithValue("@TotalAmount", totalAmount);
                            cmdUpdateCart.ExecuteNonQuery();

                            // Valider la transaction
                            transaction.Commit();

                            // Rediriger vers une page de confirmation simple
                            TempData["PaymentSuccess"] = "true";
                            TempData["PaymentAmount"] = totalAmount.ToString("F2");
                            TempData["PaymentMethod"] = PaymentMethod;
                            TempData["ItemsCount"] = items.Count.ToString();
                            return RedirectToPage("/Payment/Success");
                        }
                    }
                    catch (Exception ex)
                    {
                        // Annuler la transaction en cas d'erreur
                        transaction.Rollback();
                        throw new Exception("Erreur lors du traitement du paiement: " + ex.Message);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
                OnGet(); // Recharger les données
                return Page();
            }
        }
    }

    // Classe pour les informations des items du panier
    public class CartItemInfo
    {
        public int CartItemId { get; set; }
        public int RecordId { get; set; }
        public int VehicleId { get; set; }
        public int SlotId { get; set; }
        public string LicensePlate { get; set; }
        public string VehicleType { get; set; }
        public string SlotNumber { get; set; }
        public DateTime EntryTime { get; set; }
        public string Duration { get; set; }
        public decimal TotalPrice { get; set; }
    }
}