using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Utility;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ChelseaShopLiteVersion.ViewComponents
{
    public class ShoppingCartViewComponent : ViewComponent
    {
        private readonly ICartRepository _cartRepository;

        public ShoppingCartViewComponent(ICartRepository cartRepository)
        {
            _cartRepository = cartRepository;
        }


        public async Task<IViewComponentResult> InvokeAsync()
        {
            //get the user ID


            var claimIdentity = (ClaimsIdentity)User.Identity;

            var claim = claimIdentity.FindFirst(ClaimTypes.NameIdentifier);

            //user is logged in  
            if (claim != null)
            {
                if(HttpContext.Session.GetInt32(StaticDetails.SessionCart) == null)
                {
                    HttpContext.Session.SetInt32(StaticDetails.SessionCart, _cartRepository.GetAll(u => u.ApplicationUserId == claim.Value).Count());

                }
                return View(HttpContext.Session.GetInt32(StaticDetails.SessionCart));
            }
            else
            {
                HttpContext.Session.Clear();
                return View(0) ;
            }

        }
    }
}
