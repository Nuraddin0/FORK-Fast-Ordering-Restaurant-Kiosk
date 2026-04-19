using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Models;
using FORK.Repositories;

namespace FORK.Pages
{
    public class CartModel : PageModel
    {
        private readonly OrderRepository _orderRepository;

        public CartModel(OrderRepository orderRepository)
        {
            _orderRepository = orderRepository;
        }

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
            // 1. Read "Cart" from HttpContext.Session
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
            {
                return RedirectToPage("/Index");
            }

            var cartItems = JsonSerializer.Deserialize<List<CartItem>>(cartJson);
            if (cartItems == null || !cartItems.Any())
            {
                return RedirectToPage("/Index");
            }

            // 2. Calculate GrandTotal
            var grandTotal = cartItems.Sum(item => item.Price * item.Quantity);

            // 3. Create new Order record
            var newOrder = new Order
            {
                OrderTimestamp = DateTime.UtcNow,
                TotalAmount = grandTotal,
                CurrentState = "Pending",
                EstimatedWaitTime = 15 // Set an arbitrary wait time for now
            };

            // 4. Map CartItems to OrderDetails
            var orderDetails = cartItems.Select(item => new OrderDetail
            {
                MenuItemID = item.MenuItemID,
                Quantity = item.Quantity,
                UnitSnapshotPrice = item.Price // Capture the snapshot price exactly based on the cart
            }).ToList();

            // 5. Execute ADO.NET Database Transaction
            _orderRepository.PlaceOrder(newOrder, orderDetails);

            // 6. Clear the Session Cart
            HttpContext.Session.Remove("Cart");

            // 7. Redirect to Success Page and pass the new OrderID
            return RedirectToPage("/Success", new { orderId = newOrder.OrderID });
        }
    }
}
