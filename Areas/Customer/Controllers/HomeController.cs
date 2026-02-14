using System.Diagnostics;
using System.Security.Claims;
using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChelseaShopLiteVersion.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IProductRepository _productRepository;
        private readonly ICartRepository _cartRepository;

        public HomeController(ILogger<HomeController> logger, IProductRepository productRepository, ICartRepository cartRepository)
        {
            _logger = logger;
            _productRepository = productRepository;
            _cartRepository = cartRepository;
        }

        public IActionResult Index()
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;

            var claim = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);

            //user is logged in  
            if(claim !=null)
            {
                HttpContext.Session.SetInt32(StaticDetails.SessionCart, _cartRepository.GetAll(u => u.ApplicationUserId == claim.Value).Count());

            }

            IEnumerable<Product> products = _productRepository.GetAll(includeProperties:"Category");
            return View(products);
        }

        [HttpGet]
        public IActionResult ProductDetails(int productid)
        {
            ShoppingCart cart = new()
            {
                Product = _productRepository.GetValue(u => u.ProductId == productid, includeProperties: "Category"),
                Count = 1,
                ProductId = productid
            };
            return View(cart);
        }

        [HttpPost]
        [Authorize]
        public IActionResult ProductDetails(ShoppingCart cart)
        {
            var claimIdentity = (ClaimsIdentity)User.Identity;

            var UserId = claimIdentity.FindFirst(ClaimTypes.NameIdentifier).Value;

            cart.ApplicationUserId = UserId;

            //
            ShoppingCart cartFromDb = _cartRepository.GetValue(u=>u.ApplicationUserId == UserId && u.ProductId == cart.ProductId);
            // if the cart is exist we dont add new, just add count 
            if (cartFromDb != null)
            {
                cartFromDb.Count += cart.Count;
                _cartRepository.Update(cartFromDb);
                _cartRepository.Save();

            }
            else
            {
                //add cart 
                _cartRepository.Add(cart);
                _cartRepository.Save();
                HttpContext.Session.SetInt32(StaticDetails.SessionCart, _cartRepository.GetAll(u => u.ApplicationUserId == UserId).Count());

            }
            TempData["Success"] = "Added To Cart Successfully";

            return RedirectToAction("Index");
        }
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
