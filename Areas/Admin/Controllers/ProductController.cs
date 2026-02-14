using Chelsea.DataAccess.Repository;
using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Models.ViewModels;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.DotNet.Scaffolding.Shared.Messaging;

namespace ChelseaShopLiteVersion.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = StaticDetails.Role_Admin)]

    public class ProductController : Controller

    {
        private IProductRepository _productRepository;
        private ICategoryRepository _categoryRepository;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public ProductController(IWebHostEnvironment webHostEnvironment ,IProductRepository productRepository, ICategoryRepository categoryRepository) 
        {
            _productRepository = productRepository;
            _categoryRepository = categoryRepository;
            _webHostEnvironment = webHostEnvironment;   // we use this one to access to the wwwroot folder 
        
        }
            
        public IActionResult ProductPage()
        {
            List<Product> getAllProduct = _productRepository.GetAll(includeProperties: "Category").ToList();


            return View(getAllProduct);
        }

        public IActionResult UpSert(int? id) // update and Insert
        {
            //retrieve data for Category
            ProductVM productVM = new()
            {
                CategoryList = _categoryRepository.GetAll().Select(u => new SelectListItem
                {
                    Text = u.Name,
                    Value = u.Id.ToString()
                }),
                product = new Product()
            };
            
            if(id == 0 || id == null)// create
            {
                return View(productVM);
            }
            else
            {
                //update
                productVM.product = _productRepository.GetValue(u => u.ProductId == id);
                return View(productVM);
            }
        }

        [HttpPost]
        public IActionResult UpSert(ProductVM productVM, IFormFile? file) // update and Insert
        {
            if (ModelState.IsValid)
            {
                string wwwRootPath = _webHostEnvironment.WebRootPath;
                if(file !=null)
                {
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName); // rename file + get the . tag name 
                    string productPath = Path.Combine(wwwRootPath, @"Img\product");

                    if (!string.IsNullOrEmpty(productVM.product.ImgUrl))
                    {
                        //delete the old image
                        var oldImagePath = Path.Combine(wwwRootPath, productVM.product.ImgUrl.TrimStart('\\'));
                        if (System.IO.File.Exists(oldImagePath))
                        {
                            System.IO.File.Delete(oldImagePath);
                        }
                    }
                    using (var fileStream = new FileStream(Path.Combine(productPath, fileName),FileMode.Create))
                    {
                        file.CopyTo(fileStream);
                    }
                    productVM.product. ImgUrl = @"\Img\product\" + fileName;
                }
                if(productVM.product.ProductId == 0)
                {
                    _productRepository.Add(productVM.product);
                    _productRepository.Save();
                    TempData["Success"] = " Created Successfully";
                }
                else
                {
                    _productRepository.Update(productVM.product);
                    _productRepository.Save();
                    TempData["Success"] = " Updated Successfullyyyyyyy";
                }
              
                return RedirectToAction("Productpage");
            }else
            {
                productVM.CategoryList = _categoryRepository.GetAll().Select(u => new SelectListItem
                {
                    Text = u.Name,
                    Value = u.Id.ToString()
                });
                TempData["Error"] = " Action Unsuccessful";

                return View(productVM);
            }
        }



        #region APICALLS
        [HttpGet]
        public IActionResult GetAll()
        {
            List<Product> getAllProduct = _productRepository.GetAll(includeProperties: "Category").ToList();

            return Json(new { data = getAllProduct });

        }

        [HttpDelete]
        public IActionResult Delete(int? id)
        {
            var selectedProduct = _productRepository.GetValue(u =>u.ProductId == id);

            if(selectedProduct == null)
            {
                return Json(new { success = false, message = "Error while Deleting" });
            }

            var oldImagePath = Path.Combine(_webHostEnvironment.WebRootPath, selectedProduct.ImgUrl.TrimStart('\\'));
            if (System.IO.File.Exists(oldImagePath))
            {
                System.IO.File.Delete(oldImagePath);
            }

            _productRepository.Remove(selectedProduct);
            _productRepository.Save();

            return Json(new { success=true, message="Delete Successfully" });

        }
        #endregion




    }
}
