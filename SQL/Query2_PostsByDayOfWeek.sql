USE StackOverflow2010;
GO

SET DATEFIRST 7;

WITH VoteCounts AS
(
    SELECT
        PostId,
        SUM(CASE WHEN VoteTypeId = 2 THEN 1 ELSE 0 END) AS Upvotes,
        SUM(CASE WHEN VoteTypeId = 3 THEN 1 ELSE 0 END) AS Downvotes
    FROM dbo.Votes
    WHERE VoteTypeId IN (2, 3)
    GROUP BY PostId
)
SELECT
    CASE p.PostTypeId
        WHEN 1 THEN 'Question'
        WHEN 2 THEN 'Answer'
    END AS PostType,
    DATENAME(WEEKDAY, p.CreationDate) AS DayOfWeek,
    COUNT(*) AS TotalPosts,
    SUM(ISNULL(vc.Upvotes, 0)) AS TotalUpvotes,
    SUM(ISNULL(vc.Downvotes, 0)) AS TotalDownvotes,
    CAST(SUM(ISNULL(vc.Upvotes, 0)) AS FLOAT)
        / NULLIF(SUM(ISNULL(vc.Downvotes, 0)), 0) AS UpvoteToDownvoteRatio
FROM dbo.Posts p
LEFT JOIN VoteCounts vc
    ON p.Id = vc.PostId
WHERE p.PostTypeId IN (1, 2)
GROUP BY
    p.PostTypeId,
    DATENAME(WEEKDAY, p.CreationDate),
    DATEPART(WEEKDAY, p.CreationDate)
ORDER BY
    UpvoteToDownvoteRatio DESC;