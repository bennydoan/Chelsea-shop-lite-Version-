using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Models.ViewModels;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Stripe;
using Stripe.Checkout;
using Stripe.Climate;
using System.Data;
using System.Diagnostics;
using System.Security.Claims;

namespace ChelseaShopLiteVersion.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize]
    //[Authorize(Roles = StaticDetails.Role_Admin)]
    public class OrderController : Controller
    {
        private readonly IOrderHeader _orderHeader;
        private readonly IOrderDetail _orderDetail;
        [BindProperty]
        public OrderVm OrderVm {  get; set; }


        public OrderController(IOrderHeader orderHeader, IOrderDetail orderDetail)
        {
            _orderHeader = orderHeader;
            _orderDetail = orderDetail;
        }

        public IActionResult OrderPage()
        {
            return View();
        }

        public IActionResult Details (int orderId)
        {
            OrderVm = new()
            {
                OrderHeader = _orderHeader.GetValue(u => u.Id == orderId, includeProperties: "User"),
                OrderDetails = _orderDetail.GetAll(u => u.OrderHeaderId == orderId, includeProperties: "Product"),
            };

            return View(OrderVm);

        }
        // update details post 
        [HttpPost]
        [Authorize(Roles = StaticDetails.Role_Admin + "," + StaticDetails.Role_Employee)]
        public IActionResult UpdateOrderDetail()
        {
        
            var orderHeaderFromDb = _orderHeader.GetValue(u => u.Id == OrderVm.OrderHeader.Id);

            orderHeaderFromDb.Name = OrderVm.OrderHeader.Name;
            orderHeaderFromDb.PhoneNumber = OrderVm.OrderHeader.PhoneNumber;
            orderHeaderFromDb.StreetAddress = OrderVm.OrderHeader.StreetAddress;
            orderHeaderFromDb.City = OrderVm.OrderHeader.City;
            orderHeaderFromDb.State = OrderVm.OrderHeader.State;
            orderHeaderFromDb.PostalCode = OrderVm.OrderHeader.PostalCode;

            if (!string.IsNullOrEmpty(OrderVm.OrderHeader.Carrier))
            {
                orderHeaderFromDb.Carrier = OrderVm.OrderHeader.Carrier;
            }
            if (!string.IsNullOrEmpty(OrderVm.OrderHeader.TrackingNumber))
            {
                orderHeaderFromDb.TrackingNumber = OrderVm.OrderHeader.TrackingNumber;
            }

            _orderHeader.Update(orderHeaderFromDb);
            _orderHeader.Save();

            TempData["Success"] = "Order Details Updated Successfully";

            return RedirectToAction("Details", new { orderId = OrderVm.OrderHeader.Id });
        }


        [HttpPost]
        [Authorize(Roles = StaticDetails.Role_Admin + "," + StaticDetails.Role_Employee)]
        public IActionResult Processing()
        {
            var getOrderHeaderFromDb = _orderHeader.GetValue(u => u.Id == OrderVm.OrderHeader.Id);

           if(getOrderHeaderFromDb!= null)
           {
                getOrderHeaderFromDb.OrderStatus = StaticDetails.StatusInProcess;
                _orderHeader.Update(getOrderHeaderFromDb);
                _orderHeader.Save();
           }

            TempData["Success"] = "Order Status Updated";

            return RedirectToAction("Details", new { orderId = OrderVm.OrderHeader.Id });
        }

        [HttpPost]
        [Authorize(Roles = StaticDetails.Role_Admin + "," + StaticDetails.Role_Employee)]
        public IActionResult Shipped()
        {
            var getOrderHeaderFromDb = _orderHeader.GetValue(u => u.Id == OrderVm.OrderHeader.Id);

            if (getOrderHeaderFromDb != null)
            {
                getOrderHeaderFromDb.OrderStatus = StaticDetails.StatusShipped;
                getOrderHeaderFromDb.TrackingNumber = OrderVm.OrderHeader.TrackingNumber;
                getOrderHeaderFromDb.Carrier = OrderVm.OrderHeader.Carrier;
                getOrderHeaderFromDb.ShippingDate = DateTime.Now;

                // update payment date for Company
                if(getOrderHeaderFromDb.PaymentStatus == StaticDetails.PaymentStatusDelayedPayment)
                {
                    getOrderHeaderFromDb.PaymentDueDate = DateOnly.FromDateTime( DateTime.Now.AddDays(30));
                }

                _orderHeader.Update(getOrderHeaderFromDb);
                _orderHeader.Save();
            }

            TempData["Success"] = "Order Status Updated";

            return RedirectToAction("Details", new { orderId = OrderVm.OrderHeader.Id });
        }


        [HttpPost]
        [Authorize(Roles = StaticDetails.Role_Admin + "," + StaticDetails.Role_Employee)]
        public IActionResult CancelOrder()
        {
            var getOrderHeaderFromDb = _orderHeader.GetValue(u => u.Id == OrderVm.OrderHeader.Id);
           //if the order has been paid for 
            if(getOrderHeaderFromDb.PaymentStatus == StaticDetails.PaymentStatusApproved)
            {
                var options = new RefundCreateOptions
                {
                    Reason = RefundReasons.RequestedByCustomer,
                    PaymentIntent = getOrderHeaderFromDb.PaymentIntentId
                };

                var service = new RefundService();
                Refund refund = service.Create(options);

                _orderHeader.UpdateStatus(getOrderHeaderFromDb.Id,StaticDetails.StatusCancelled,StaticDetails.StatusRefunded);
            }

            else
            {
                _orderHeader.UpdateStatus(getOrderHeaderFromDb.Id, StaticDetails.StatusCancelled, StaticDetails.StatusCancelled);

            }
            _orderHeader.Save();
            TempData["Success"] = "Order Cancelled Updated";

            return RedirectToAction("Details", new { orderId = OrderVm.OrderHeader.Id });

        }

        [ActionName("Details")]
        [HttpPost]
        public IActionResult Details_PAY_NOW()
        {
            OrderVm.OrderHeader = _orderHeader.GetValue(u => u.Id == OrderVm.OrderHeader.Id, includeProperties: "User");
            OrderVm.OrderDetails = _orderDetail.GetAll(u => u.OrderHeaderId == OrderVm.OrderHeader.Id, includeProperties: "Product");

            //stripe
            var domain = "https://localhost:7072/"; // the  default URL
            var options = new Stripe.Checkout.SessionCreateOptions
            {
                SuccessUrl = domain + $"admin/Order/PaymentConfirmation?orderHeaderId={OrderVm.OrderHeader.Id}",
                CancelUrl = domain + $"admin/Order/Details?orderId={OrderVm.OrderHeader.Id}",
                LineItems = new List<Stripe.Checkout.SessionLineItemOptions>(),
                Mode = "payment",
            };

            foreach (var item in OrderVm.OrderDetails)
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
            Session session = service.Create(options);
            _orderHeader.UpdateStripePaymentID(OrderVm.OrderHeader.Id, session.Id, session.PaymentIntentId);
            _orderHeader.Save();
            //redirect url
            Response.Headers.Add("Location", session.Url);
            return new StatusCodeResult(303);

        }

        
        public IActionResult PaymentConfirmation(int orderHeaderId)
        {
            OrderHeader orderHeader = _orderHeader.GetValue(u => u.Id == orderHeaderId, includeProperties: "User");
            if (orderHeader.PaymentStatus == StaticDetails.PaymentStatusDelayedPayment)
            {
                //this is company, we redirect to stripe straightaway 
                var service = new SessionService();
                Session session = service.Get(orderHeader.SessionId);
                if (session.PaymentStatus.ToLower() == "paid")
                {
                    _orderHeader.UpdateStripePaymentID(orderHeaderId, session.Id, session.PaymentIntentId);
                    _orderHeader.UpdateStatus(orderHeaderId, orderHeader.OrderStatus, StaticDetails.PaymentStatusApproved);
                    _orderHeader.Save();
                }
            }
           
            return View(orderHeaderId);
        }




        // we are gonna use data table 
        #region APICALLS
        [HttpGet]
        public IActionResult GetAll(string status)
        {
            IEnumerable<OrderHeader> getOrderHeader;

            if(User.IsInRole(StaticDetails.Role_Admin) || User.IsInRole(StaticDetails.Role_Employee))
            {
                getOrderHeader = _orderHeader.GetAll(includeProperties: "User").ToList();
            }
            else
            {
                var claimsIdentity = (ClaimsIdentity)User.Identity; //we can get user email, name , id 
               
                var userId = claimsIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;
                getOrderHeader = _orderHeader.GetAll(u => u.ApplicationUserId == userId, includeProperties: "User");
            }



            switch (status)
            {
                case "pending":
                    getOrderHeader = getOrderHeader.Where(u => u.OrderStatus == StaticDetails.StatusPending);
                    break;
                case "inprocess":
                    getOrderHeader = getOrderHeader.Where(u => u.OrderStatus == StaticDetails.StatusInProcess);
                    break;
                case "completed":
                    getOrderHeader = getOrderHeader.Where(u => u.OrderStatus == StaticDetails.StatusShipped);
                    break;
                case "approved":
                    getOrderHeader = getOrderHeader.Where(u => u.OrderStatus == StaticDetails.StatusApproved);
                    break;
                default:
                    break;
            }

            return Json(new { data = getOrderHeader });
        }
        #endregion
    }
}
