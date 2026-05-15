using CahootAssessment.Models;

namespace CahootAssessment.ViewModels
{
    public class SearchPageViewModel
    {
        public string Query { get; set; } = "";
        public List<SearchResult> Results { get; set; } = new();
        public int CurrentPage { get; set; } = 1;
        public int TotalResults { get; set; }
        public int PageSize { get; set; } = 10;
        public int TotalPages => (int)Math.Ceiling((double)TotalResults / PageSize);
    }
}