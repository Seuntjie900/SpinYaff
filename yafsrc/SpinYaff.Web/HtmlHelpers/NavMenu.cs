/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Web.HtmlHelpers;

using SpinYaff.Types.Navigation;

/// <summary>
/// Renders the entries of a menu of the forum (<see cref="INavigationService"/>) as the items of a dropdown menu: the
/// entries of the menu itself and the sections as sub menus, in their order.
/// </summary>
public static class NavMenuHtmlHelper
{
    /// <summary>
    /// Renders the entries of a menu as the items of a dropdown menu.
    /// </summary>
    /// <param name="menu">The menu.</param>
    /// <returns>The items.</returns>
    public static async Task<IHtmlContent> RenderDropdownMenuAsync(NavMenu menu)
    {
        var context = BoardContext.Current;
        var navigation = context.Get<INavigationService>();

        var items = await navigation.GetMenuAsync(menu);

        var content = new HtmlContentBuilder();

        // the entries of the menu itself and the sections, by their order
        var entries = items.Where(i => i.Section.IsNotSet()).Select(i => (i.Order, Item: i, Section: (NavSection)null))
            .Concat(navigation.GetSections(menu).Select(s => (s.Order, Item: (NavItem)null, Section: s)))
            .OrderBy(e => e.Order);

        foreach (var (_, item, section) in entries)
        {
            if (item is not null)
            {
                content.AppendHtml(RenderItem(context, navigation, item));
                continue;
            }

            var sectionItems = items.Where(i => i.Section == section.Key).ToList();

            // a section without an entry the user can see is not shown
            if (sectionItems.Count > 0)
            {
                content.AppendHtml(RenderSection(context, navigation, section, sectionItems));
            }
        }

        return content;
    }

    /// <summary>
    /// The text of an entry.
    /// </summary>
    private static string GetText(BoardContext context, NavItem item) =>
        item.Text ?? context.Get<ILocalization>().GetText(item.TextPage, item.TextTag);

    /// <summary>
    /// Renders an entry.
    /// </summary>
    private static TagBuilder RenderItem(BoardContext context, INavigationService navigation, NavItem item)
    {
        return RenderMenuItem(
            item.CssClass.IsSet() ? $"dropdown-item {item.CssClass}" : "dropdown-item",
            GetText(context, item),
            context.Get<ILinkBuilder>().GetLink(item.Page, item.RouteValues),
            navigation.IsActive(item),
            false,
            item.Icon);
    }

    /// <summary>
    /// Renders a section as a sub menu, active when one of its entries is.
    /// </summary>
    private static TagBuilder RenderSection(
        BoardContext context,
        INavigationService navigation,
        NavSection section,
        List<NavItem> items)
    {
        var listItem = new TagBuilder(HtmlTag.Li);

        listItem.AddCssClass("dropdown dropend");

        listItem.InnerHtml.AppendHtml(
            RenderMenuItem(
                "dropdown-item dropdown-toggle subdropdown-toggle",
                context.Get<ILocalization>().GetText(section.TextPage, section.TextTag),
                "#",
                navigation.IsActive(section),
                true,
                section.Icon));

        var list = new TagBuilder(HtmlTag.Ul);

        list.AddCssClass("dropdown-menu dropdown-submenu");

        items.ForEach(item => list.InnerHtml.AppendHtml(RenderItem(context, navigation, item)));

        listItem.InnerHtml.AppendHtml(list);

        return listItem;
    }

    /// <summary>
    /// Renders a link of the menu (in a list item, unless it is the toggle of a sub menu).
    /// </summary>
    private static TagBuilder RenderMenuItem(
        string cssClass,
        string linkText,
        string linkUrl,
        bool isActive,
        bool isDropDownToggle,
        string iconName)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass(isActive ? $"{cssClass} active" : cssClass);

        link.MergeAttribute(HtmlAttribute.Rel, "nofollow");
        link.MergeAttribute(HtmlAttribute.Role, HtmlTag.Button);
        link.MergeAttribute("data-bs-toggle", isDropDownToggle ? "dropdown" : "tooltip");
        link.MergeAttribute(HtmlAttribute.Href, linkUrl);
        link.MergeAttribute(HtmlAttribute.Title, linkText);

        // Icon
        var iconTag = new TagBuilder(HtmlTag.I);

        iconTag.AddCssClass($"fas fa-{iconName} me-1");

        iconTag.TagRenderMode = TagRenderMode.Normal;

        link.InnerHtml.AppendHtml(iconTag);

        // Text
        link.InnerHtml.Append(linkText);

        if (isDropDownToggle)
        {
            return link;
        }

        var listItem = new TagBuilder(HtmlTag.Li);
        listItem.InnerHtml.AppendHtml(link);

        return listItem;
    }
}
