namespace GymSystem.Web.ViewModels.Members
{
    public class MemberListPageViewModel
    {
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalCount { get; set; }
        public bool HasPreviousPage => Page > 1;
        public bool HasNextPage => Page < TotalPages;
        public IEnumerable<MemberListViewModel> Members { get; set; } = new List<MemberListViewModel>();
    }
}
