namespace CahootAssessment.Models
{
    public class SearchResult
    {
        public int Id { get; set; }
        public int PostTypeId { get; set; }
        public string PostType { get; set; } = "";
        public string Title { get; set; } = "";
        public string Excerpt { get; set; } = "";   // 140-char slice of Body
        public int Score { get; set; }
        public int AnswerCount { get; set; }
        public int UpVotes { get; set; }
        public int DownVotes { get; set; }
        public int OwnerId { get; set; }
        public string OwnerDisplayName { get; set; } = "Anonymous";
        public int OwnerReputation { get; set; }
        public int BadgeCount { get; set; }
        public DateTime CreationDate { get; set; }
        public int TotalCount { get; set; }         // for pagination
    }
}