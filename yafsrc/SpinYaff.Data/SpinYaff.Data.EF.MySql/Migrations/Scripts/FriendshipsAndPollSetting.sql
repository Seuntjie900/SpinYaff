-- Upstream YAF.NET 844f7abda4 and df569560ba (data only, no schema change); {YafQ} is the qualifier (YafMigration).
-- The friendships that only one of the two members removed (before the fix of the friends, the other member still
-- listed the removed friend): an approved row without the row of the other member is deleted.
-- MySQL does not delete from a table that its subquery reads: the ids are read in a derived table first.
DELETE FROM `{YafQ}Buddy` WHERE `ID` IN (SELECT x.`ID` FROM (
    SELECT a.`ID` FROM `{YafQ}Buddy` a WHERE a.`Approved` = 1 AND NOT EXISTS (
        SELECT 1 FROM `{YafQ}Buddy` b WHERE b.`FromUserID` = a.`ToUserID` AND b.`ToUserID` = a.`FromUserID`)) x);
-- The board setting AllowUsersHidePollResults was saved as allowviewpollvotesifnopollacces: the value is kept.
INSERT INTO `{YafQ}Registry` (`Name`, `Value`, `BoardID`)
    SELECT 'allowusershidepollresults', o.`Value`, o.`BoardID` FROM (SELECT * FROM `{YafQ}Registry`) o
    WHERE LOWER(o.`Name`) = 'allowviewpollvotesifnopollacces' AND NOT EXISTS (
        SELECT 1 FROM (SELECT * FROM `{YafQ}Registry`) n WHERE LOWER(n.`Name`) = 'allowusershidepollresults'
        AND (n.`BoardID` = o.`BoardID` OR (n.`BoardID` IS NULL AND o.`BoardID` IS NULL)));
DELETE FROM `{YafQ}Registry` WHERE LOWER(`Name`) = 'allowviewpollvotesifnopollacces';
