# SpinYaff Chat

A real-time chat room for SpinYaff (based on [YAF.NET](https://yetanotherforum.net)): all members of the forum can write to each other on one page (`/Chat`). The messages are sent with SignalR and saved in the forum database, in the table of the extension (`yaf_Chat_Message`).

![The chat page with a conversation of four members](docs/chat.png)

- Members only: guests are sent to the login page, suspended members can read but not write
- Shows the latest 100 messages, new messages appear right away for everybody
- Messages of the same member within a few minutes are grouped, the times are shown in the time zone of the reader
- Uses the theme of the forum, including light and dark mode

## Prerequisites

* SpinYaff with `SpinYaff.RazorPages`, integrated in an ASP.NET Core application as the `Forums` area, on any of its databases (SQL Server, MySQL, PostgreSQL, SQLite)

## Usage

1. Reference the `SpinYaff.UI.Chat` project (or package)

2. Register the extension and map the chat hub in `Program.cs`, next to the hubs of the forum

   ```csharp
   using SpinYaff.UI.Chat;

   ...

   builder.Services.AddYafCore(builder.Configuration)
          .AddForumExtension<ChatExtension>();

   ...

   app.MapYafHubs();

   app.MapHub<AllChatHub>("/AllChatHub");
   ```

3. Link to the chat, e.g. in your `_Layout.cshtml`

   ```html
   <a class="nav-link" asp-area="Chat" asp-page="/Index">Chat</a>
   ```

On every start the forum creates or upgrades the table of the chat (`<qualifier>Chat_Message`, with its own migrations history `<qualifier>__EFMigrationsHistory_Chat`). A forum that had the YAF.NET 4 chat (`YAFNET.UI.Chat`) keeps its messages: the first start copies them, per board, from the old table `<qualifier>ChatMessage`, which is left in place.

The chat page comes with a simple layout (name of the board, links to the forum and the chat, light/dark mode, login). To show it in the layout of your site, add your own `Areas/Chat/Pages/Shared/_Layout.cshtml`. Your layout needs the theme css of the forum, `~/css/forum.min.css` (icons) and a `Scripts` section; the chat page brings its own styles and script.

## Development

The script `wwwroot/js/chat.min.js` is built from `wwwroot/lib/chat.ts` with webpack when the npm packages are restored (`npm install` in this folder); without them the build uses the committed script.

A change of the table: change `ChatDbContext`, then generate a migration (with SQLite, it runs on every database) and change its base class to `YafExtensionMigration`:

```cmd
dotnet ef migrations add <Name> -p SpinYaff.UI/SpinYaff.UI.Chat -s SpinYaff.UI/SpinYaff.UI.Chat -o Migrations
```

## License

SpinYaff, like Yet Another Forum.NET, is licensed under the Apache 2.0 license.
