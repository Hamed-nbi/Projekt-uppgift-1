-- Lägger till kolumnen för avbrutna auktioner i en databas som skapades före PR #34.
-- schema.sql använder CREATE TABLE IF NOT EXISTS och ändrar inte befintliga tabeller,
-- så skriptet måste köras en gång i user10 och user10_prod (inte i user10_tests,
-- som återskapas från schema.sql vid varje testkörning).
ALTER TABLE auctions
    ADD COLUMN cancelled_at DATETIME(6) NULL COMMENT 'UTC' AFTER end_time;
