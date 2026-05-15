USE StackOverflow2010;

-- Step 1: Verify Full-Text Search is installed (must return 1)
SELECT FULLTEXTSERVICEPROPERTY('IsFulltextInstalled');

-- Step 2: Check if a catalog already exists
SELECT name FROM sys.fulltext_catalogs;

-- Step 3: Create catalog if none exists
CREATE FULLTEXT CATALOG ftCatalog AS DEFAULT;

-- Step 4: Create the full-text index on Posts
CREATE FULLTEXT INDEX ON Posts(Title, Body)
    KEY INDEX PK_Posts__Id
    ON ftCatalog
    WITH CHANGE_TRACKING AUTO;

-- Step 5: Monitor build progress (0 = done, 1 = still building)
SELECT name, FULLTEXTCATALOGPROPERTY(name, 'PopulateStatus') AS Status
FROM sys.fulltext_catalogs;