# Sample extension

A small forum extension (Razor class library) that shows the extension points of YAF.NET: pages with their
security, menu entries, embedded texts, settings, a notification type and an install step. See `docs/extensions.md`.

Register it in the website's `Program.cs`:

```csharp
builder.Services.AddYafCore(builder.Configuration, "/")
       .AddForumExtension<HelloExtension>();
```

and reference the project. The pages are `Hello/Public` (everyone), `Hello/Members` (members) and `Hello/Admin`
(admins with the page access). They are under `Pages/Hello`, so they run in the root forum application
(`YetAnotherForum.NET`). In a forum that lives in an area (`YAFNET.RazorPages`), put them under `Areas/Forums/Pages`.

On `Hello/Members` a member can wave at the admins: the admins get a `Hello.Waved` notification (the
notification list, and push notifications if they switch them on) that links to `Hello/Public`; opening that page
marks it as read.
