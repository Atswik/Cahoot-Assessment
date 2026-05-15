USE StackOverflow2010;
GO

SET DATEFIRST 7;

WITH PostsPerWeek AS
(
    SELECT
        DATEADD(DAY, 1 - DATEPART(WEEKDAY, p.CreationDate), CAST(p.CreationDate AS DATE)) AS WeekStart,
        SUM(CASE WHEN p.PostTypeId = 1 THEN 1 ELSE 0 END) AS QuestionCount,
        SUM(CASE WHEN p.PostTypeId = 2 THEN 1 ELSE 0 END) AS AnswerCount
    FROM dbo.Posts p
    WHERE p.PostTypeId IN (1, 2)
    GROUP BY DATEADD(DAY, 1 - DATEPART(WEEKDAY, p.CreationDate), CAST(p.CreationDate AS DATE))
),
AcceptedAnswersPerWeek AS
(
    SELECT
        DATEADD(DAY, 1 - DATEPART(WEEKDAY, a.CreationDate), CAST(a.CreationDate AS DATE)) AS WeekStart,
        COUNT(*) AS AcceptedAnswerCount
    FROM dbo.Posts q
    INNER JOIN dbo.Posts a
        ON q.AcceptedAnswerId = a.Id
    WHERE q.PostTypeId = 1
      AND a.PostTypeId = 2
      AND q.AcceptedAnswerId IS NOT NULL
    GROUP BY DATEADD(DAY, 1 - DATEPART(WEEKDAY, a.CreationDate), CAST(a.CreationDate AS DATE))
),
VotesPerWeek AS
(
    SELECT
        DATEADD(DAY, 1 - DATEPART(WEEKDAY, v.CreationDate), CAST(v.CreationDate AS DATE)) AS WeekStart,
        COUNT(*) AS VoteCount
    FROM dbo.Votes v
    GROUP BY DATEADD(DAY, 1 - DATEPART(WEEKDAY, v.CreationDate), CAST(v.CreationDate AS DATE))
),
NewUsersPerWeek AS
(
    SELECT
        DATEADD(DAY, 1 - DATEPART(WEEKDAY, u.CreationDate), CAST(u.CreationDate AS DATE)) AS WeekStart,
        COUNT(*) AS NewUsers
    FROM dbo.Users u
    GROUP BY DATEADD(DAY, 1 - DATEPART(WEEKDAY, u.CreationDate), CAST(u.CreationDate AS DATE))
),
ActiveUsersPerWeek AS
(
    SELECT
        DATEADD(DAY, 1 - DATEPART(WEEKDAY, p.CreationDate), CAST(p.CreationDate AS DATE)) AS WeekStart,
        COUNT(DISTINCT p.OwnerUserId) AS ActiveUsers
    FROM dbo.Posts p
    WHERE p.OwnerUserId IS NOT NULL
    GROUP BY DATEADD(DAY, 1 - DATEPART(WEEKDAY, p.CreationDate), CAST(p.CreationDate AS DATE))
)
SELECT
    ppw.WeekStart AS WeekStartDate,
    ISNULL(ppw.QuestionCount, 0) AS Questions,
    ISNULL(ppw.AnswerCount, 0) AS Answers,
    ISNULL(aapw.AcceptedAnswerCount, 0) AS AcceptedAnswers,
    ISNULL(vpw.VoteCount, 0) AS TotalVotes,
    ISNULL(nupw.NewUsers, 0) AS NewUsers,
    ISNULL(aupw.ActiveUsers, 0) AS ActiveUsers
FROM PostsPerWeek ppw
LEFT JOIN AcceptedAnswersPerWeek aapw
    ON ppw.WeekStart = aapw.WeekStart
LEFT JOIN VotesPerWeek vpw
    ON ppw.WeekStart = vpw.WeekStart
LEFT JOIN NewUsersPerWeek nupw
    ON ppw.WeekStart = nupw.WeekStart
LEFT JOIN ActiveUsersPerWeek aupw
    ON ppw.WeekStart = aupw.WeekStart
ORDER BY ppw.WeekStart DESC;