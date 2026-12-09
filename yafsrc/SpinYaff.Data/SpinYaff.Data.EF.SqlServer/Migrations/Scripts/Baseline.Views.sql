-- The views of the baseline (50-13), as the OrmLite installer creates them (SqlServerDbInformation.CreateViews
-- and CreateIndexViews): schema bound, three of them with a clustered index. {YafQ} is the object qualifier.
GO

CREATE VIEW [dbo].[{YafQ}vaccess_group] WITH SCHEMABINDING AS select e.BoardID,b.UserID,c.ForumID,d.AccessMaskID,b.GroupID,ReadAccess = convert(int,d.Flags & 1),PostAccess = convert(int,d.Flags & 2),ReplyAccess = convert(int,d.Flags & 4),PriorityAccess = convert(int,d.Flags & 8),PollAccess = convert(int,d.Flags & 16),VoteAccess = convert(int,d.Flags & 32),ModeratorAccess = convert(int,d.Flags & 64),EditAccess = convert(int,d.Flags & 128),DeleteAccess = convert(int,d.Flags & 256),AdminGroup = convert(int,e.Flags & 1) from [dbo].[{YafQ}UserGroup] b INNER JOIN [dbo].[{YafQ}ForumAccess] c on c.GroupID=b.GroupID INNER JOIN [dbo].[{YafQ}AccessMask] d on d.AccessMaskID=c.AccessMaskID INNER JOIN [dbo].[{YafQ}Group] e on e.GroupID=b.GroupID
GO

CREATE VIEW [dbo].[{YafQ}vaccess_null] WITH SCHEMABINDING AS select a.UserID,ForumID = convert(int,0),GroupID = convert(int,0),AccessMaskID = convert(int, 0),ReadAccess = convert(int, 0),PostAccess = convert(int, 0),ReplyAccess = convert(int, 0),PriorityAccess = convert(int, 0),PollAccess = convert(int, 0),VoteAccess = convert(int, 0),ModeratorAccess = convert(int, 0),EditAccess = convert(int, 0),DeleteAccess = convert(int, 0),AdminGroup = convert(int, 0) from [dbo].[{YafQ}User] a
GO

CREATE VIEW [dbo].[{YafQ}vaccess_user] WITH SCHEMABINDING AS select b.UserID,b.ForumID,c.AccessMaskID,GroupID = convert(int, 0),ReadAccess = convert(int, c.Flags & 1),PostAccess = convert(int, c.Flags & 2),ReplyAccess = convert(int, c.Flags & 4),PriorityAccess = convert(int, c.Flags & 8),PollAccess = convert(int, c.Flags & 16),VoteAccess = convert(int, c.Flags & 32),ModeratorAccess = convert(int, c.Flags & 64),EditAccess = convert(int, c.Flags & 128),DeleteAccess = convert(int, c.Flags & 256),AdminGroup = convert(int, 0) from [dbo].[{YafQ}UserForum] b INNER JOIN [dbo].[{YafQ}AccessMask] c on c.AccessMaskID=b.AccessMaskID
GO

CREATE VIEW [dbo].[{YafQ}vaccessfull] WITH SCHEMABINDING AS select UserID,ForumID,MAX(ReadAccess) AS ReadAccess,MAX(PostAccess) AS PostAccess,MAX(ReplyAccess) AS ReplyAccess,MAX(PriorityAccess) AS PriorityAccess,MAX(PollAccess) AS PollAccess,MAX(VoteAccess) AS VoteAccess,MAX(ModeratorAccess) AS ModeratorAccess,MAX(EditAccess) AS EditAccess,MAX(DeleteAccess) AS DeleteAccess,MAX(AdminGroup) as AdminGroup FROM ( select UserID, ForumID, ReadAccess, PostAccess, ReplyAccess, PriorityAccess, PollAccess, VoteAccess, ModeratorAccess, EditAccess, DeleteAccess, AdminGroup from [dbo].[{YafQ}vaccess_user] b union all select  UserID, ForumID, ReadAccess, PostAccess, ReplyAccess, PriorityAccess, PollAccess, VoteAccess, ModeratorAccess, EditAccess, DeleteAccess, AdminGroup from [dbo].[{YafQ}vaccess_group] b union all select  UserID, ForumID, ReadAccess, PostAccess, ReplyAccess, PriorityAccess, PollAccess, VoteAccess, ModeratorAccess, EditAccess, DeleteAccess, AdminGroup from [dbo].[{YafQ}vaccess_null] b ) access GROUP BY UserID,ForumID
GO

CREATE VIEW [dbo].[{YafQ}vaccess] WITH SCHEMABINDING AS select  UserID = a.UserID,ForumID = x.ForumID,IsAdmin = max(convert(int, b.Flags & 1)),IsForumModerator = max(convert(int, b.Flags & 8)),IsModerator = (select count(1) from[dbo].[{YafQ}UserGroup] v1,[dbo].[{YafQ}Group] w2,[dbo].[{YafQ}ForumAccess] x,[dbo].[{YafQ}AccessMask] y where v1.UserID = a.UserID and w2.GroupID = v1.GroupID and x.GroupID = w2.GroupID and y.AccessMaskID = x.AccessMaskID and (y.Flags & 64) <> 0),ReadAccess = max(x.ReadAccess),PostAccess = max(x.PostAccess),ReplyAccess = max(x.ReplyAccess),PriorityAccess = max(x.PriorityAccess),PollAccess = max(x.PollAccess),VoteAccess = max(x.VoteAccess),ModeratorAccess = max(x.ModeratorAccess),EditAccess = max(x.EditAccess),DeleteAccess = max(x.DeleteAccess) from [dbo].[{YafQ}vaccessfull] as x WITH(NOLOCK) INNER JOIN [dbo].[{YafQ}UserGroup] a WITH(NOLOCK) on a.UserID=x.UserID INNER JOIN [dbo].[{YafQ}Group] b WITH(NOLOCK) on b.GroupID=a.GroupID GROUP BY a.UserID,x.ForumID
GO

CREATE UNIQUE CLUSTERED INDEX [{YafQ}vaccess_user_UserForum_PK] ON [dbo].[{YafQ}vaccess_user] ([UserID] ASC, [ForumID] ASC, [AccessMaskID] ASC, [GroupID] ASC)
GO

CREATE UNIQUE CLUSTERED INDEX [{YafQ}vaccess_null_UserForum_PK] ON [dbo].[{YafQ}vaccess_null] ([UserID] ASC, [ForumID] ASC, [AccessMaskID] ASC, [GroupID] ASC)
GO

CREATE UNIQUE CLUSTERED INDEX [{YafQ}vaccess_group_UserForum_PK] ON [dbo].[{YafQ}vaccess_group] ([UserID] ASC, [ForumID] ASC, [AccessMaskID] ASC, [GroupID] ASC)
