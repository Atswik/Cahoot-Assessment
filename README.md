# Cahoot Assessment - Stack Overflow Search

An ASP.NET Core MVC web application built using a local copy of the `StackOverflow2010` database (~10GB). The app provides a Stack Overflow-style post search experience with full-text search, paginated results, and browser push notifications. Two SQL analysis queries are also included as part of the assessment.

## Project Overview

| Task | Description |
|---|---|
| 1 | ASP.NET Core MVC search app with push notifications |
| 2 | SQL query - post counts by day of week with upvote/downvote ratio |
| 3 | SQL query - aggregate weekly stats across the full database |

## Prerequisites

- Windows machine
- Visual Studio 2022 or newer
- .NET 8.0 SDK or newer
- SQL Server Developer or Express Edition
- SQL Server Management Studio (SSMS)
- StackOverflow2010 database restored locally
- **SQL Server Full-Text Search** feature installed (required - see setup below)


## Database Setup

### 1. Attach / Restore the Database

Download the Stack Overflow 2010 database from [Brent Ozar's archive](https://www.brentozar.com/archive/2015/10/how-to-download-the-stack-overflow-database-via-bittorrent/), extract it, and restore or attach it in SSMS. Confirm the database name is `StackOverflow2010`.

Verify the tables are available:

```sql
USE StackOverflow2010;

SELECT TOP 10 * FROM dbo.Posts;
SELECT TOP 10 * FROM dbo.Users;
SELECT TOP 10 * FROM dbo.Votes;
SELECT TOP 10 * FROM dbo.Badges;
```

### 2. Install Full-Text Search

Open **SQL Server Installation Center** → **Add features to an existing instance** → check:

```
Full-Text and Semantic Extractions for Search
```

Complete the installer and restart SQL Server. Verify it installed:

```sql
SELECT FULLTEXTSERVICEPROPERTY('IsFulltextInstalled');
-- Must return 1 before continuing
```

### 3. Create the Full-Text Index

Run this in SSMS against `StackOverflow2010`:

```sql
USE StackOverflow2010;

-- Check what full-text catalog already exists (one may already be present)
SELECT name FROM sys.fulltext_catalogs;

-- If none exists, create one
CREATE FULLTEXT CATALOG ftCatalog AS DEFAULT;

-- Create the full-text index on Posts (Title and Body)
CREATE FULLTEXT INDEX ON Posts(Title, Body)
    KEY INDEX PK_Posts__Id
    ON ftCatalog
    WITH CHANGE_TRACKING AUTO;
```

The index builds in the background. Wait until it finishes before running the app:

```sql
-- 0 = done, 1 = still building
SELECT name, FULLTEXTCATALOGPROPERTY(name, 'PopulateStatus') AS Status
FROM sys.fulltext_catalogs;
```

### 4. Create Performance Indexes

Run this in SSMS:

```sql
USE StackOverflow2010;

CREATE INDEX IX_Posts_Search
    ON Posts(PostTypeId, Score DESC)
    INCLUDE (Title, Body, AnswerCount, OwnerUserId, CreationDate);

CREATE INDEX IX_Votes_PostId
    ON Votes(PostId, VoteTypeId);

CREATE INDEX IX_Badges_UserId
    ON Badges(UserId);

CREATE INDEX IX_Posts_OwnerUserId
    ON Posts(OwnerUserId);

CREATE INDEX IX_Posts_PostTypeId_CreationDate
    ON Posts(PostTypeId, CreationDate)
    INCLUDE (Score, AnswerCount, OwnerUserId, AcceptedAnswerId);

CREATE INDEX IX_Users_CreationDate
    ON Users(CreationDate);
```

## Compile & Run Instructions

### Task 1 - Web App

1. Clone or download this repository
2. Open `CahootAssessment.slnx` in Visual Studio
3. Open `appsettings.json` and update the connection string:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=StackOverflow2010;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

If your SSMS server name is `.\SQLEXPRESS`, use:

```json
"DefaultConnection": "Server=.\\SQLEXPRESS;Database=StackOverflow2010;Trusted_Connection=True;TrustServerCertificate=True;"
```

4. Press `Ctrl + F5` to run without debugging
5. Navigate to `https://localhost:{port}/Search`
6. Enter a search term (e.g. `python list`, `null pointer`, `javascript`) and click Search

Each result shows:
- Post title (or parent question title for answers)
- 140-character plain-text excerpt
- Score and answer count
- Author name, reputation, badge count, and date

Results are paginated at 10 per page with previous/next navigation.

#### Push Notifications

A bell icon (🔔) sits in the search bar. Click it to grant permission. After each search completes, a system notification appears showing how many results were found. If nothing happens after clicking the bell, check that:
- Browser notifications are not blocked for localhost (check the 🔒 in the address bar → Site settings → Notifications)
- The app is being served over HTTPS or localhost

### Tasks 2 & 3 - SQL Queries

1. Open SSMS and connect to your SQL Server instance
2. Open `SQL/Query2_PostsByDayOfWeek.sql` and execute it.
3. Open `SQL/Query3_WeeklyAggregate.sql` and execute it.

Both queries include `USE StackOverflow2010` at the top, so no additional setup needed.


## Approach & Methodology

### Schema

The five main tables used are `Posts`, `Users`, `Votes`, `Badges`, and `Comments`. Posts covers both questions and answers via `PostTypeId` (1 = Question, 2 = Answer). Answers link to their parent question via `ParentId`, and questions track their accepted answer via `AcceptedAnswerId`.

### Search

Search uses SQL Server Full-Text Search via `CONTAINS((p.Title, p.Body), @Query)`. Results are scored and paginated using `OFFSET / FETCH NEXT`. Vote counts and badge counts are pre-aggregated using `GROUP BY` in subqueries rather than correlated row-by-row lookups, which made a significant difference in response time.

For answers, a self-join on `Posts` retrieves the parent question title, displayed as "Answer to: [question title]". This join was too expensive before Full-Text Search was in place (LIKE + self-join pushed times to ~50 seconds). Once FTS handled filtering, the self-join became a simple primary-key lookup across 10 rows per page, negligible.

### Full-Text Search vs LIKE

Before FTS was installed, search used `LIKE '%term%'`. This forces SQL Server to scan every row in the Posts table - no index can help with a leading wildcard. Query times were ~10 seconds. With FTS, the same search completes in under 1 second using an inverted word index.

### SQL Query 2 - Posts by Day of Week

Votes are pre-aggregated per post in a CTE to avoid row-by-row subqueries, then joined to Posts and grouped by `PostTypeId` and day of week. `NULLIF` handles division by zero on the ratio. `SET DATEFIRST 7` is set explicitly so Sunday is consistently the first day of the week.

### SQL Query 3 - Weekly Aggregate

Each metric (questions, answers, accepted answers, votes, new users, active users) is isolated in its own CTE and joined on `WeekStart`. Week boundaries are calculated by subtracting `DATEPART(WEEKDAY) - 1` days from each date to land on that week's Sunday.


## Assumptions

- **Week starts on Sunday**: `SET DATEFIRST 7` set explicitly in both queries
- **Active users**: defined as users who created at least one post in a given week; users who only voted or commented are excluded
- **Accepted answers**: bucketed by the answer's creation date, not the question's
- **Upvote = VoteTypeId 2, Downvote = VoteTypeId 3**: other vote types excluded from ratio calculation
- **Anonymous posts** (`OwnerUserId IS NULL`): included in post counts, excluded from active user counts
- **FTS multi-word queries**: terms are searched individually with AND, so results contain all words but not necessarily as an exact phrase


## Limitations

- **Push notifications are browser-local**: uses the browser Notifications API rather than server-sent push (which would require VAPID keys and a background service); notifications only fire while the tab is open
- **Search scope**: searches Title and Body only; tags, comments, and user names are not searched
- **FTS noise words**: very short or extremely common terms may not match as expected due to FTS stopword filtering
- **TotalCount overhead**: `COUNT(*) OVER()` is necessary for accurate pagination but adds marginal overhead on very broad queries
