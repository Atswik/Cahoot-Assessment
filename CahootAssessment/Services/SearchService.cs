using CahootAssessment.Models;
using Microsoft.Data.SqlClient;

namespace CahootAssessment.Services
{
    public class SearchService
    {
        private readonly string _connectionString;

        public SearchService(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")!;
        }

        public async Task<List<SearchResult>> SearchAsync(string query, int page, int pageSize = 10)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            Console.WriteLine($"SearchAsync started: {query}");

            var results = new List<SearchResult>();
            int offset = (page - 1) * pageSize;
            string likeQuery = $"%{query}%";

            const string sql = @"
    SELECT
        p.Id,
        p.PostTypeId,
        CASE p.PostTypeId WHEN 1 THEN 'Question' ELSE 'Answer' END AS PostType,
        CASE p.PostTypeId
            WHEN 1 THEN ISNULL(p.Title, '(No Title)')
            WHEN 2 THEN ISNULL(parent.Title, '(No Title)')
        END                                        AS Title,
        LEFT(ISNULL(p.Body, ''), 500)              AS Body,
        ISNULL(p.Score, 0)                         AS Score,
        ISNULL(p.AnswerCount, 0)                   AS AnswerCount,
        ISNULL(u.Id, 0)                            AS OwnerId,
        ISNULL(u.DisplayName, 'Anonymous')         AS OwnerDisplayName,
        ISNULL(u.Reputation, 0)                    AS OwnerReputation,
        ISNULL(bc.BadgeCount, 0)                   AS BadgeCount,
        ISNULL(vc.UpVotes,    0)                   AS UpVotes,
        ISNULL(vc.DownVotes,  0)                   AS DownVotes,
        p.CreationDate,
        COUNT(*) OVER ()                           AS TotalCount
    FROM Posts p
    LEFT JOIN Posts parent ON p.ParentId = parent.Id
    LEFT JOIN Users u ON p.OwnerUserId = u.Id
    LEFT JOIN (
        SELECT UserId, COUNT(*) AS BadgeCount
        FROM   Badges GROUP BY UserId
    ) bc ON u.Id = bc.UserId
    LEFT JOIN (
        SELECT PostId,
               SUM(CASE WHEN VoteTypeId = 2 THEN 1 ELSE 0 END) AS UpVotes,
               SUM(CASE WHEN VoteTypeId = 3 THEN 1 ELSE 0 END) AS DownVotes
        FROM   Votes GROUP BY PostId
    ) vc ON p.Id = vc.PostId
    WHERE p.PostTypeId IN (1, 2)
      AND CONTAINS((p.Title, p.Body), @Query)
    ORDER BY p.Score DESC, p.CreationDate DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            await using var conn = new SqlConnection(_connectionString);
            await conn.OpenAsync();
            Console.WriteLine($"Connection opened: {sw.ElapsedMilliseconds} ms");
            await using var cmd = new SqlCommand(sql, conn);
            //cmd.Parameters.AddWithValue("@Query", $"\"{query}\"");
            cmd.Parameters.AddWithValue("@Query", string.Join(" AND ", query.Split(' ')
                .Where(w => w.Length > 0)
                .Select(w => $"\"{w}\"")));
            cmd.Parameters.AddWithValue("@Offset", offset);
            cmd.Parameters.AddWithValue("@PageSize", pageSize);
            cmd.CommandTimeout = 60;

            Console.WriteLine($"Before ExecuteReader: {sw.ElapsedMilliseconds}ms");
            await using var reader = await cmd.ExecuteReaderAsync();
            Console.WriteLine($"After ExecuteReader: {sw.ElapsedMilliseconds}ms");
            while (await reader.ReadAsync())
            {
                string rawBody = reader["Body"]?.ToString() ?? "";
                string stripped = System.Text.RegularExpressions.Regex.Replace(rawBody, "<.*?>", " ");
                string excerpt = stripped.Length > 140 ? stripped[..140] + "…" : stripped;

                //string rawTitle = reader["Title"].ToString()!;
                //string title = rawTitle;
                //if ((int)reader["PostTypeId"] == 2)
                //{
                //    string strippedTitle = System.Text.RegularExpressions.Regex.Replace(rawTitle, "<.*?>", " ");
                //    strippedTitle = System.Net.WebUtility.HtmlDecode(strippedTitle).Trim();
                //    title = strippedTitle.Length > 80 ? strippedTitle[..80] + "..." : strippedTitle;
                //}

                results.Add(new SearchResult
                {
                    Id = (int)reader["Id"],
                    PostTypeId = (int)reader["PostTypeId"],
                    PostType = reader["PostType"].ToString()!,
                    Title = reader["Title"].ToString()!,
                    Excerpt = excerpt,
                    Score = (int)reader["Score"],
                    AnswerCount = (int)reader["AnswerCount"],
                    UpVotes = (int)reader["UpVotes"],
                    DownVotes = (int)reader["DownVotes"],
                    OwnerId = (int)reader["OwnerId"],
                    OwnerDisplayName = reader["OwnerDisplayName"].ToString()!,
                    OwnerReputation = (int)reader["OwnerReputation"],
                    BadgeCount = (int)reader["BadgeCount"],
                    CreationDate = (DateTime)reader["CreationDate"],
                    TotalCount = (int)reader["TotalCount"]
                });
            }
            Console.WriteLine($"Finished reading results: {sw.ElapsedMilliseconds}ms");

            return results;
        }
    }
}