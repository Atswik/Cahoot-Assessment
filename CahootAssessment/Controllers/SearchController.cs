using CahootAssessment.Services;
using CahootAssessment.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CahootAssessment.Controllers
{
    public class SearchController : Controller
    {
        private readonly SearchService _searchService;

        public SearchController(SearchService searchService)
        {
            _searchService = searchService;
        }

        public IActionResult Index()
        {
            return View(new SearchPageViewModel());
        }

        [HttpGet]
        public async Task<IActionResult> Results(string q, int page = 1)
        {
            if (string.IsNullOrWhiteSpace(q))
                return RedirectToAction("Index");

            var results = await _searchService.SearchAsync(q, page);

            var vm = new SearchPageViewModel
            {
                Query = q,
                Results = results,
                CurrentPage = page,
                TotalResults = results.FirstOrDefault()?.TotalCount ?? 0
            };

            // Return partial for AJAX progressive loading
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest")
                return PartialView("_ResultsPartial", vm);

            return View(vm);
        }
    }
}