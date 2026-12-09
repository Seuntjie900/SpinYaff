-- The views of the baseline (50-04), as the OrmLite installer creates them (PostgreSQLDbInformation.CreateViews).
-- {YafQ} is the object qualifier (YafMigrationNames).

CREATE VIEW "{YafQ}vaccess_group" AS
 SELECT e."BoardID",
    b."UserID",
    c."ForumID",
    d."AccessMaskID",
    b."GroupID",
    d."Flags" & 1 AS "ReadAccess",
    d."Flags" & 2 AS "PostAccess",
    d."Flags" & 4 AS "ReplyAccess",
    d."Flags" & 8 AS "PriorityAccess",
    d."Flags" & 16 AS "PollAccess",
    d."Flags" & 32 AS "VoteAccess",
    d."Flags" & 64 AS "ModeratorAccess",
    d."Flags" & 128 AS "EditAccess",
    d."Flags" & 256 AS "DeleteAccess",
    e."Flags" & 1 AS "AdminGroup"
   FROM "{YafQ}UserGroup" b
     JOIN "{YafQ}ForumAccess" c ON c."GroupID" = b."GroupID"
     JOIN "{YafQ}AccessMask" d ON d."AccessMaskID" = c."AccessMaskID"
     JOIN "{YafQ}Group" e ON e."GroupID" = b."GroupID";

CREATE VIEW "{YafQ}vaccess_null" AS
 SELECT "UserID",
    0 AS "ForumID",
    0 AS "ReadAccess",
    0 AS "PostAccess",
    0 AS "ReplyAccess",
    0 AS "PriorityAccess",
    0 AS "PollAccess",
    0 AS "VoteAccess",
    0 AS "ModeratorAccess",
    0 AS "EditAccess",
    0 AS "DeleteAccess",
    0 AS "AdminGroup"
   FROM "{YafQ}User" a;

CREATE VIEW "{YafQ}vaccess_user" AS
 SELECT b."UserID",
    b."ForumID",
    c."AccessMaskID",
    c."Flags" & 1 AS "ReadAccess",
    c."Flags" & 2 AS "PostAccess",
    c."Flags" & 4 AS "ReplyAccess",
    c."Flags" & 8 AS "PriorityAccess",
    c."Flags" & 16 AS "PollAccess",
    c."Flags" & 32 AS "VoteAccess",
    c."Flags" & 64 AS "ModeratorAccess",
    c."Flags" & 128 AS "EditAccess",
    c."Flags" & 256 AS "DeleteAccess"
   FROM "{YafQ}UserForum" b
     JOIN "{YafQ}AccessMask" c ON c."AccessMaskID" = b."AccessMaskID";

CREATE VIEW "{YafQ}vaccessfull" AS
 SELECT b."UserID",
    b."ForumID",
    c."Flags" & 1 AS "ReadAccess",
    c."Flags" & 2 AS "PostAccess",
    c."Flags" & 4 AS "ReplyAccess",
    c."Flags" & 8 AS "PriorityAccess",
    c."Flags" & 16 AS "PollAccess",
    c."Flags" & 32 AS "VoteAccess",
    c."Flags" & 64 AS "ModeratorAccess",
    c."Flags" & 128 AS "EditAccess",
    c."Flags" & 256 AS "DeleteAccess",
    0 AS "AdminGroup"
   FROM "{YafQ}UserForum" b
     JOIN "{YafQ}AccessMask" c ON c."AccessMaskID" = b."AccessMaskID"
UNION ALL
 SELECT b."UserID",
    c."ForumID",
    d."Flags" & 1 AS "ReadAccess",
    d."Flags" & 2 AS "PostAccess",
    d."Flags" & 4 AS "ReplyAccess",
    d."Flags" & 8 AS "PriorityAccess",
    d."Flags" & 16 AS "PollAccess",
    d."Flags" & 32 AS "VoteAccess",
    d."Flags" & 64 AS "ModeratorAccess",
    d."Flags" & 128 AS "EditAccess",
    d."Flags" & 256 AS "DeleteAccess",
    e."Flags" & 1 AS "AdminGroup"
   FROM "{YafQ}UserGroup" b
     JOIN "{YafQ}ForumAccess" c ON c."GroupID" = b."GroupID"
     JOIN "{YafQ}AccessMask" d ON d."AccessMaskID" = c."AccessMaskID"
     JOIN "{YafQ}Group" e ON e."GroupID" = b."GroupID"
UNION ALL
 SELECT a."UserID",
    0 AS "ForumID",
    0 AS "ReadAccess",
    0 AS "PostAccess",
    0 AS "ReplyAccess",
    0 AS "PriorityAccess",
    0 AS "PollAccess",
    0 AS "VoteAccess",
    0 AS "ModeratorAccess",
    0 AS "EditAccess",
    0 AS "DeleteAccess",
    0 AS "AdminGroup"
   FROM "{YafQ}User" a;

CREATE VIEW "{YafQ}vaccess" AS
 SELECT a."UserID",
    x_1."ForumID",
    max(b."Flags" & 1) AS "IsAdmin",
    max(b."Flags" & 2) AS "IsGuest",
    max(b."Flags" & 8) AS "IsForumModerator",
    ( SELECT count(1) AS expr1
           FROM "{YafQ}UserGroup" v
             JOIN "{YafQ}Group" w ON v."GroupID" = w."GroupID"
             CROSS JOIN "{YafQ}ForumAccess" x
             CROSS JOIN "{YafQ}AccessMask" y
          WHERE v."UserID" = a."UserID" AND x."GroupID" = w."GroupID" AND y."AccessMaskID" = x."AccessMaskID" AND (y."Flags" & 64) <> 0) AS "IsModerator",
    max(x_1."ReadAccess") AS "ReadAccess",
    max(x_1."PostAccess") AS "PostAccess",
    max(x_1."ReplyAccess") AS "ReplyAccess",
    max(x_1."PriorityAccess") AS "PriorityAccess",
    max(x_1."PollAccess") AS "PollAccess",
    max(x_1."VoteAccess") AS "VoteAccess",
    max(x_1."ModeratorAccess") AS "ModeratorAccess",
    max(x_1."EditAccess") AS "EditAccess",
    max(x_1."DeleteAccess") AS "DeleteAccess"
   FROM "{YafQ}vaccessfull" x_1
     JOIN "{YafQ}UserGroup" a ON a."UserID" = x_1."UserID"
     JOIN "{YafQ}Group" b ON b."GroupID" = a."GroupID"
  GROUP BY a."UserID", x_1."ForumID";
