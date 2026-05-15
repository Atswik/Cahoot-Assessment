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