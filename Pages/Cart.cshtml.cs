using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using FORK.Models;
using FORK.Repositories;
using FORK.Services;
using FORK.Hubs;

namespace FORK.Pages
{
    public class CartModel : PageModel
    {
        private readonly IOrderRepository _orderRepository;
        private readonly IMenuItemRepository _menuItemRepository;
        private readonly IMLRecommendationService _mlService;
        private readonly IHubContext<OrderHub> _hubContext;

        public CartModel(IOrderRepository orderRepository, IMenuItemRepository menuItemRepository, IMLRecommendationService mlService, IHubContext<OrderHub> hubContext)
        {
            _orderRepository = orderRepository;
            _menuItemRepository = menuItemRepository;
            _mlService = mlService;
            _hubContext = hubContext;
        }

        public List<CartItem> CartItems { get; set; } = new List<CartItem>();
        public decimal GrandTotal { get; set; }

        public List<MenuItem> RecommendedItems { get; set; } = new List<MenuItem>();

        public async Task<IActionResult> OnGetAsync()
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

            // Removed ML call to prevent blocking UI on cart open
            return Page();
        }

        public async Task<IActionResult> OnGetRecommendationsAsync()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            var items = new List<CartItem>();
            if (!string.IsNullOrEmpty(cartJson))
            {
                items = JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
            }

            var cartItemIds = items.Select(c => c.MenuItemID).ToList();
            var recommendations = await _mlService.GetRecommendationsAsync(cartItemIds);

            return new JsonResult(recommendations);
        }

        public IActionResult OnPostAddToCart(int menuItemId)
        {
            var item = _menuItemRepository.GetMenuItemById(menuItemId);
            if (item == null)
            {
                if (Request.Headers["X-Requested-With"] == "Fetch") return new JsonResult(new { success = false });
                return RedirectToPage();
            }

            List<CartItem> cart = new List<CartItem>();
            var cartJson = HttpContext.Session.GetString("Cart");
            if (!string.IsNullOrEmpty(cartJson))
            {
                cart = JsonSerializer.Deserialize<List<CartItem>>(cartJson);
            }

            int totalCurrentQuantityInCart = cart.Where(c => c.MenuItemID == menuItemId).Sum(c => c.Quantity);
            if ((totalCurrentQuantityInCart + 1) > item.CurrentStockQuantity)
            {
                // Ignoring error handling in cart add for recommendations to keep it simple
                if (Request.Headers["X-Requested-With"] == "Fetch") return new JsonResult(new { success = false });
                return RedirectToPage();
            }

            // In recommendations, we are adding plain items without flags
            var existingItem = cart.FirstOrDefault(c => c.MenuItemID == menuItemId && string.IsNullOrEmpty(c.CustomizationFlags));
            if (existingItem != null)
            {
                existingItem.Quantity += 1;
            }
            else
            {
                cart.Add(new CartItem
                {
                    MenuItemID = item.MenuItemID,
                    Name = item.Name,
                    Price = item.Price,
                    Quantity = 1,
                    CustomizationFlags = null
                });
            }

            HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cart));
            if (Request.Headers["X-Requested-With"] == "Fetch")
            {
                return new JsonResult(new { success = true });
            }
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostCheckoutAsync()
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

            // Calculate dynamic wait time based on current kitchen load and the newly requested items
            int estimatedWait = _orderRepository.CalculateEstimatedWaitTime(cartItems);

            // 3. Create new Order record
            var newOrder = new Order
            {
                OrderTimestamp = DateTime.UtcNow,
                TotalAmount = grandTotal,
                CurrentState = "Pending",
                EstimatedWaitTime = estimatedWait
            };

            // 4. Map CartItems to OrderDetails
            var orderDetails = cartItems.Select(item => new OrderDetail
            {
                MenuItemID = item.MenuItemID,
                Quantity = item.Quantity,
                UnitSnapshotPrice = item.Price, // Capture the snapshot price exactly based on the cart
                CustomizationFlags = item.CustomizationFlags
            }).ToList();

            // 5. Execute ADO.NET Database Transaction
            await _orderRepository.PlaceOrder(newOrder, orderDetails);

            // Notify KDS of the new active order
            await _hubContext.Clients.All.SendAsync("ReceiveNewOrder");

            // 6. Clear the Session Cart
            HttpContext.Session.Remove("Cart");

            // 7. Redirect to Success Page and pass the new OrderID
            return RedirectToPage("/Success", new { orderId = newOrder.OrderID });
        }
    }
}
