using Chelsea.DataAccess.Data;
using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ChelseaShopLiteVersion.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = StaticDetails.Role_Admin)]
    public class UserController : Controller
    {
        private readonly AppDbContext _context;
        public UserController(AppDbContext context)
        {
            _context = context;
        }
        public IActionResult Index()
        {
            return View();
        }

        #region API CALLS

        [HttpGet]
        public IActionResult GetAll()
        {
            List<ApplicationUser> userList = _context.ApplicationUsers.Include(u=>u.company).ToList();

            var userRoles = _context.UserRoles.ToList();
            var roles = _context.Roles.ToList();    
            foreach (var user in userList)
            {
                var roleId = userRoles.FirstOrDefault(u => u.UserId == user.Id).RoleId;
                user.Role = roles.FirstOrDefault(u => u.Id == roleId).Name;
            }
            return Json(new { data = userList });

            
        }
        #endregion


    }
}
