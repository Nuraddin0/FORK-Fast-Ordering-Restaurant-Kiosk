using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Models;

namespace FORK.Pages
{
    public class CartModel : PageModel
    {
        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal GrandTotal { get; set; }

        public void OnGet()
        {
            // Read "Cart" from HttpContext.Session
            var cartJson = HttpContext.Session.GetString("Cart");
            if (!string.IsNullOrEmpty(cartJson))
            {
                // Deserialize to List<CartItem>
                CartItems = JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
                
                // Calculate GrandTotal
                GrandTotal = CartItems.Sum(item => item.Price * item.Quantity);
            }
        }

        public IActionResult OnPostCheckout()
        {
            // TODO: Wire this up to the OrderRepository database transaction next
            // 1. Create a new Order record
            // 2. Loop through cart items and map them to OrderDetails
            // 3. Complete database transaction
            // 4. Clear the session cart 
            // 5. Redirect to an Order Confirmation / Success page
            
            return RedirectToPage("/Index");
        }
    }
}
