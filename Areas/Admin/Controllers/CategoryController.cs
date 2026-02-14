using Chelsea.DataAccess.Data;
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
    public class CategoryController : Controller
    {
        private readonly ICategoryRepository _categoryRepo;
        public CategoryController(ICategoryRepository categoryRepo)
        {
            _categoryRepo = categoryRepo;
         
        }
        public async Task< IActionResult> CategoryPage()
        {
            var Categories = _categoryRepo.GetAll().ToList();
            return View(Categories);
        }

        public async Task<IActionResult> CreateCategory()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateCategory(Category submitedCategories)
        {
           

            if (ModelState.IsValid)
            {
                 _categoryRepo.Add(submitedCategories);
                _categoryRepo.Save();

                 TempData["success"] = "Category Created";

                return RedirectToAction("CategoryPage");


            }
            TempData["Error"] = "Can Not Create";

            return View();

        }

        public async Task<IActionResult> EditCategory(int id)
        {
           

            if (id == null || id == 0)
            {
                return NotFound();
            }

            Category retrievedCategoryFromDb =  _categoryRepo.GetValue(u=>u.Id == id);

            if (retrievedCategoryFromDb == null)
            {
                return NotFound();
            }

         

            return View(retrievedCategoryFromDb);
        }

        [HttpPost]
        public async Task<IActionResult> EditCategory(Category editCategory)
        {
            if(ModelState.IsValid)
            {
               
                _categoryRepo.Update(editCategory);
                _categoryRepo.Save();
                TempData["Success"] = "Edited Successfully";


                return RedirectToAction("CategoryPage");
            }
            TempData["Error"] = "Can Not Edit";
            return View(editCategory);
        }
        public async Task<IActionResult> DeleteCategory(int id)
        {


            if (id == null || id == 0)
            {
                return NotFound();
            }

            Category retrievedCategoryFromDb = _categoryRepo.GetValue(u=>u.Id==id);

            if (retrievedCategoryFromDb == null)
            {
                return NotFound();
            }



            return View(retrievedCategoryFromDb);
        }


        [HttpPost, ActionName("DeleteCategory")]
        public async Task<IActionResult> DeletePost(int id)
        {

            Category deleteCategory = _categoryRepo.GetValue(u => u.Id == id);

            if (deleteCategory != null)
            {
                _categoryRepo.Remove(deleteCategory);
                _categoryRepo.Save();
                TempData["Success"] = "Deleted Successfully";
                return RedirectToAction("CategoryPage");
            }

            TempData["Error"] = "Can Not Delete";

            return View(deleteCategory);
        }


    }
}
