using Chelsea.DataAccess.Data;
using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Models.ViewModels;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using System.Security.Claims;

namespace ChelseaShopLiteVersion.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CartController : Controller
    {
        private readonly ICartRepository _cartRepository;
        private readonly IApplicationUser _userRepository;
        private readonly IOrderHeader _orderHeaderRepository;
        private readonly IOrderDetail _orderDetailRepository;

        [BindProperty]
        public ShoppingCartVM ShoppingCartVM { get; set; }
        
        public CartController(AppDbContext appDbContext, IOrderDetail orderDetailRepository, ICartRepository cartRepository, IApplicationUser userRepository, IOrderHeader orderRepository)
        {
            _cartRepository = cartRepository;
            _userRepository = userRepository;
            _orderHeaderRepository = orderRepository;
            _orderDetailRepository = orderDetailRepository;
      
        }
        //helper
        private double GetPriceBasedOnQuantity(ShoppingCart cart)
        {
            if (cart.Count >= 1 && cart.Count <= 10)
            {
                return cart.Product.Price;
            }
            else if (cart.Count >= 10 && cart.Count <= 20)
            {
                return cart.Product.Price10;
            }
            else
            {
                return cart.Product.Price20;
            }
        }

        public IActionResult CartSummary()
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var UserId = claimIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;

            ShoppingCartVM carts = new()
            {
                CartList = _cartRepository.GetAll(u => u.ApplicationUserId == UserId, includeProperties: "Product"),
                orderHeader = new()
            };

            carts.orderHeader.User = _userRepository.GetValue(u => u.Id == UserId);
            carts.orderHeader.Name = carts.orderHeader.User.Name;
            carts.orderHeader.PhoneNumber = carts.orderHeader.User.PhoneNumber;
            carts.orderHeader.StreetAddress = carts.orderHeader.User.StreetAddress;
            carts.orderHeader.City = carts.orderHeader.User.City;
            carts.orderHeader.State = carts.orderHeader.User.State;
            carts.orderHeader.PostalCode = carts.orderHeader.User.PostalCode;

            foreach (var c in carts.CartList)
            {

                c.Price = GetPriceBasedOnQuantity(c);
                carts.orderHeader.OrderTotal += (c.Price * c.Count);
            }
            return View(carts);
        }

        [HttpPost]
        [ActionName("CartSummary")]
        public IActionResult CartSummaryPost()
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;
            var UserId = claimIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;

            // Use the bound property and populate CartList
            ShoppingCartVM.CartList = _cartRepository.GetAll(u => u.ApplicationUserId == UserId, includeProperties: "Product");

            ShoppingCartVM.orderHeader.OrderAt = System.DateTime.Now;
            ShoppingCartVM.orderHeader.ApplicationUserId = UserId;
            //dont populate the naviageion property
            ApplicationUser applicationUser = _userRepository.GetValue(u => u.Id == UserId);


            foreach (var c in ShoppingCartVM.CartList)
            {
                c.Price = GetPriceBasedOnQuantity(c);
                ShoppingCartVM.orderHeader.OrderTotal += (c.Price * c.Count);
            }

            if (applicationUser.CompanyId.GetValueOrDefault() == 0)
            {
                //it is a regular customer account and we need to capture payment
                ShoppingCartVM.orderHeader.PaymentStatus = StaticDetails.PaymentStatusPending;
                ShoppingCartVM.orderHeader.OrderStatus = StaticDetails.StatusPending;
            }
            else
            {
                //company user
                ShoppingCartVM.orderHeader.PaymentStatus = StaticDetails.PaymentStatusDelayedPayment;
                ShoppingCartVM.orderHeader.OrderStatus = StaticDetails.StatusApproved;
            }

            _orderHeaderRepository.Add(ShoppingCartVM.orderHeader);
            _orderHeaderRepository.Save();

            foreach (var cart in ShoppingCartVM.CartList)
            {
                OrderDetail orderDetail = new()
                {
                    ProductId = cart.ProductId,
                    OrderHeaderId = ShoppingCartVM.orderHeader.Id,
                    Price = cart.Price,
                    Count = cart.Count,
                };
                _orderDetailRepository.Add(orderDetail);
                _orderDetailRepository.Save();
            }

            //Payment
            if (applicationUser.CompanyId.GetValueOrDefault() == 0)
            {
                //it is a regular customer account and we need to capture payment
                //stripe
                var domain = "https://localhost:7072/"; // the  default URL
                var options = new Stripe.Checkout.SessionCreateOptions
                {
                    SuccessUrl = domain + $"Customer/Cart/OrderConfirmation?orderHeaderId={ShoppingCartVM.orderHeader.Id}",
                    CancelUrl = domain + "Customer/Cart/CartPage",
                    LineItems = new List<Stripe.Checkout.SessionLineItemOptions>(),
                    Mode = "payment",
                };

                foreach(var item in ShoppingCartVM.CartList)
                {
                    var sessionLineItem = new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmount = (long)(item.Price * 100),
                            Currency = "aud",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = item.Product.ProductName
                            }
                        },
                        Quantity = item.Count
                    };
                    options.LineItems.Add(sessionLineItem);
                }
                var service = new SessionService();
               Session session =  service.Create(options);
                _orderHeaderRepository.UpdateStripePaymentID(ShoppingCartVM.orderHeader.Id, session.Id, session.PaymentIntentId);
                _orderHeaderRepository.Save();
                //redirect url
                Response.Headers.Add("Location", session.Url);
                return new StatusCodeResult(303);
            }

            return RedirectToAction(nameof(OrderConfirmation), new { orderHeaderId = ShoppingCartVM.orderHeader.Id });
        }

        //Payment
        public IActionResult OrderConfirmation(int orderHeaderId)
        {
            OrderHeader orderHeader = _orderHeaderRepository.GetValue(u => u.Id == orderHeaderId, includeProperties: "User");
            if (orderHeader.PaymentStatus != StaticDetails.PaymentStatusDelayedPayment)
            {
                //this is customer, we redirect to stripe straightaway 
                var service = new SessionService();
                Session session = service.Get(orderHeader.SessionId);
                if (session.PaymentStatus.ToLower() == "paid")
                {
                    _orderHeaderRepository.UpdateStripePaymentID(orderHeaderId, session.Id, session.PaymentIntentId);
                    _orderHeaderRepository.UpdateStatus(orderHeaderId, StaticDetails.StatusApproved, StaticDetails.PaymentStatusApproved);
                    _orderHeaderRepository.Save();
                }

                HttpContext.Session.Clear();

            }
            //remove cart after paid 
            List<ShoppingCart> carts = _cartRepository.GetAll(u => u.ApplicationUserId == orderHeader.ApplicationUserId).ToList();
            _cartRepository.RemoveRange(carts);
            _cartRepository.Save();
            return View(orderHeaderId);
        }


        public IActionResult CartPage()
        {
            // We get the shopping cart for a specific User 

            var claimIdentity = (ClaimsIdentity)User.Identity;


            var UserId = claimIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;

            // get cart that belong to each user 

            ShoppingCartVM carts = new()
            {
                CartList = _cartRepository.GetAll(u => u.ApplicationUserId == UserId, includeProperties: "Product"),
                orderHeader = new()
            };
            foreach(var c in carts.CartList)
            {                
                c.Price = GetPriceBasedOnQuantity(c);
                carts.orderHeader.OrderTotal += (c.Price * c.Count); 
            }
            return View(carts);
        }


        public IActionResult Plus (int cartId)
        {
            // get the cart using cartID

            var selectedCart = _cartRepository.GetValue(u=>u.Id ==  cartId);
     

            if (selectedCart != null)
            {
                selectedCart.Count++;
            }

            _cartRepository.Update(selectedCart);
            _cartRepository.Save();

            return RedirectToAction("CartPage");
        }

        public IActionResult Minus(int cartId)
        {
            // get the cart using cartID

            var selectedCart = _cartRepository.GetValue(u => u.Id == cartId, tracked: true);


            if (selectedCart != null)
            {
                if (selectedCart.Count <= 1)
                {
                    HttpContext.Session.SetInt32(StaticDetails.SessionCart, _cartRepository.GetAll(u => u.ApplicationUserId == selectedCart.ApplicationUserId).Count() - 1);

                    _cartRepository.Remove(selectedCart);
                }

                else
                {
                    selectedCart.Count--;
                    _cartRepository.Update(selectedCart);
                }
            }

            _cartRepository.Save();

            return RedirectToAction("CartPage");
        }

        public IActionResult Delete(int cartId)
        {
            // get the cart using cartID

            var selectedCart = _cartRepository.GetValue(u => u.Id == cartId,tracked:true);


            if (selectedCart != null)
            {
                HttpContext.Session.SetInt32(StaticDetails.SessionCart, _cartRepository.GetAll(u => u.ApplicationUserId == selectedCart.ApplicationUserId).Count() - 1);

                _cartRepository.Remove(selectedCart);
               _cartRepository.Save();

                TempData["Success"] = "Delete Successfullly";
            }
            else
            {
                TempData["error"] = "Error";
            }


    
            return RedirectToAction("CartPage");
        }


    }
}
