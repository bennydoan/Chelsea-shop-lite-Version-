using Chelsea.DataAccess.Repository.IRepository;
using Chelsea.Models;
using Chelsea.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ChelseaShopLiteVersion.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = StaticDetails.Role_Admin)]
    public class CompanyController : Controller
    {
        private readonly ICompanyRepository _companyRepository;

        public CompanyController(ICompanyRepository companyRepository)
        {
            _companyRepository = companyRepository;
        }

        public IActionResult CompanyPage()
        {
            var companies = _companyRepository.GetAll();
            return View(companies);
        }

        public IActionResult UpSertCompany(int? id)
        {
            if (id == null || id == 0)
            {
                // Create - Pass a new empty Company object
                return View(new Company());
            }
            else
            {
                // Update - Get existing company
                var getCompany = _companyRepository.GetValue(u => u.CompanyId == id);
                if (getCompany == null)
                {
                    return NotFound();
                }
                return View(getCompany);
            }
        }
        [HttpPost]
        public IActionResult UpSertCompany(Company company)
        {
            if (ModelState.IsValid)
            {
                if (company.CompanyId == 0)
                {
                    _companyRepository.Add(company);
                    TempData["Success"] = "Company created successfully";
                }
                else
                {
                    _companyRepository.Update(company);
                    TempData["Success"] = "Company updated successfully";
                }
                _companyRepository.Save();
                return RedirectToAction("CompanyPage");
            }
            TempData["error"] = "Something went wrong";
            return View(company);
        }

        #region APICALLS

        public IActionResult GetAll ()
        {
            List<Company> getAllCompany = _companyRepository.GetAll().ToList();
            return Json(new { data = getAllCompany });
        }

        [HttpDelete]
        public IActionResult Delete(int? id)
        {
            var getCompany = _companyRepository.GetValue(u =>u.CompanyId == id);
            if (getCompany == null)
            {
                return Json(new { success = false, message = "Error while Deleting" });
            }
            else
            {
                _companyRepository.Remove(getCompany);
                _companyRepository.Save();
                return Json(new { success = true, message = "Delete Successfully" });
            }
        }

        #endregion


    }
}
