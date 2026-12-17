# Sample extension

A small forum extension (Razor class library) that shows the extension points of SpinYaff: pages with their
security, menu entries, embedded texts, settings, a notification type and an install step. See `docs/extensions.md`.

Register it in the website's `Program.cs`:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumExtension<HelloExtension>();
```

and reference the project. The pages are `Hello/Public` (everyone), `Hello/Members` (members) and `Hello/Admin`
(admins with the page access). They are under `Pages/Hello`, so they run in the root forum application
(`SpinYaff`). In a forum that lives in an area (`SpinYaff.RazorPages`), put them under `Areas/Forums/Pages`.

`Embed/HelloDiscussion?topic=<id>` is a page in an area of its own (`Areas/Embed/Pages`) that embeds the discussion of
a topic with the `TopicDiscussion` view component: the posts, the quick reply (it returns to the page) and the pager.
The page has no topic of its own (the topic is not in `t`), the posts link to their topic and get the moderator items
of its forum. The views of the component are in the forum's pages, so the website adds their folder to the view
locations of the areas: `AreaPageViewLocationFormats.Add("/Areas/Forums/Pages/{0}.cshtml")` for a forum in an area,
`/Pages/{0}.cshtml` for the root forum application.

On `Hello/Members` a member can wave at the admins: the admins get a `Hello.Waved` notification (the
notification list, and push notifications if they switch them on) that links to `Hello/Public`; opening that page
marks it as read.
