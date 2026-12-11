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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace SpinYaff.Tests.Architecture;

using System.ComponentModel;
using System.IO;
using System.Reflection;
using System.Text;

/// <summary>
/// The public API of the forum for custom pages and extensions (20-13 step 4,
/// <c>docs/refactor-plan/20-13-public-api.md</c>): the supported types of <c>SpinYaff.Types</c>, <c>SpinYaff.Configuration</c>,
/// <c>SpinYaff.Core</c> and <c>SpinYaff.Web</c>, their public and protected members written as text and compared with
/// <c>docs/api/public-api.txt</c>. A change of the public API is a change of that file, so it shows in the review.
/// </summary>
/// <remarks>Set the environment variable <c>YAF_RECORD_SNAPSHOTS</c> to write the file again.</remarks>
[TestFixture]
public class PublicApiTests
{
    [Test]
    public void The_Public_API_Matches_The_Snapshot()
    {
        var root = FindRepositoryRoot();
        var path = Path.Combine(root, "docs", "api", "public-api.txt");
        var api = PublicApi.Write();

        if (Environment.GetEnvironmentVariable("YAF_RECORD_SNAPSHOTS") is not null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, api);
            Assert.Ignore("recorded docs/api/public-api.txt");
        }

        File.Exists(path).Should().BeTrue("docs/api/public-api.txt is the snapshot of the public API");

        var expected = File.ReadAllText(path).ReplaceLineEndings();

        if (api.ReplaceLineEndings() != expected)
        {
            Assert.Fail(
                "The public API changed. Check the change against the versioning policy (20-13-public-api.md) and "
                + "record the snapshot with YAF_RECORD_SNAPSHOTS=1.\n" + Diff(expected, api.ReplaceLineEndings()));
        }
    }

    [Test]
    public void The_Public_API_Uses_Only_Supported_Types()
    {
        var supported = PublicApi.SupportedTypes().ToHashSet();
        var violations = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var type in supported)
        {
            foreach (var (member, used) in PublicApi.ReferencedTypes(type))
            {
                if (PublicApi.IsForumType(used) && !supported.Contains(used))
                {
                    violations.Add($"{PublicApi.Name(type)}{member} uses {PublicApi.Name(used)}");
                }
            }
        }

        if (violations.Count > 0)
        {
            Assert.Fail("A supported signature must not expose an unsupported type:" + Environment.NewLine
                        + string.Join(Environment.NewLine, violations));
        }
    }

    [Test]
    public void Every_Namespace_Is_Supported_Or_Listed_As_Unsupported()
    {
        var namespaces = PublicApi.Assemblies.SelectMany(a => a.GetExportedTypes())
            .Select(t => t.Namespace ?? string.Empty).ToHashSet(StringComparer.Ordinal);

        var unclassified = namespaces
            .Where(ns => !PublicApi.SupportedNamespaces.Contains(ns) && !PublicApi.UnsupportedNamespaces.Contains(ns))
            .Order(StringComparer.Ordinal).ToList();
        var stale = PublicApi.UnsupportedNamespaces.Where(ns => !namespaces.Contains(ns))
            .Order(StringComparer.Ordinal).ToList();

        if (unclassified.Count > 0 || stale.Count > 0)
        {
            Assert.Fail(
                "Add a new namespace to PublicApi.SupportedNamespaces or PublicApi.UnsupportedNamespaces (and to "
                + "docs/extensions.md); remove a namespace that has no public types any more." + Environment.NewLine
                + string.Join(Environment.NewLine, unclassified.Select(ns => "new: " + ns).Concat(stale.Select(ns => "gone: " + ns))));
        }
    }

    [Test]
    public void The_Sample_Extension_Uses_Only_The_Public_API()
    {
        var supported = PublicApi.SupportedTypes().Select(t => t.FullName).ToHashSet(StringComparer.Ordinal);
        var root = FindRepositoryRoot();
        var sample = Path.Combine(root, "yafsrc", "samples", "SpinYaff.Sample.Extension");

        if (!Directory.Exists(sample))
        {
            Assert.Ignore("The sample extension is not available.");
        }

        // the namespaces the sample imports must have supported types (a cheap check: the host tests compile it)
        var usings = Directory.GetFiles(sample, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .SelectMany(File.ReadAllLines).Select(l => l.Trim())
            .Where(l => l.StartsWith("using SpinYaff.", StringComparison.Ordinal))
            .Select(l => l["using ".Length..].TrimEnd(';')).Distinct().ToList();

        usings.Should().OnlyContain(
            ns => supported.Any(t => t.StartsWith(ns + ".", StringComparison.Ordinal)),
            "the sample extension uses the public API only");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory is not null && !(Directory.Exists(Path.Combine(directory.FullName, "docs"))
                                           && Directory.Exists(Path.Combine(directory.FullName, "yafsrc"))))
        {
            directory = directory.Parent;
        }

        if (directory is null)
        {
            Assert.Ignore("The repository is not available next to the test binaries.");
        }

        return directory.FullName;
    }

    private static string Diff(string expected, string actual)
    {
        var old = expected.Split('\n').ToHashSet(StringComparer.Ordinal);
        var current = actual.Split('\n').ToHashSet(StringComparer.Ordinal);

        var removed = expected.Split('\n').Where(l => !current.Contains(l)).Take(40).Select(l => "- " + l);
        var added = actual.Split('\n').Where(l => !old.Contains(l)).Take(40).Select(l => "+ " + l);

        return string.Join("\n", removed.Concat(added));
    }
}

/// <summary>
/// The rules of the public API (20-13-public-api.md): a public type is supported when its namespace is a supported
/// namespace or it is one of the supported types of other namespaces, and neither it nor its declaring type is marked
/// <c>[EditorBrowsable(EditorBrowsableState.Never)]</c>. Members marked so are not part of the API either.
/// </summary>
public static class PublicApi
{
    /// <summary>
    /// The namespaces whose public types are supported, unless marked <c>[EditorBrowsable(Never)]</c>.
    /// </summary>
    public static readonly HashSet<string> SupportedNamespaces =
    [
        "SpinYaff.Types.Attributes",
        "SpinYaff.Types.Constants",
        "SpinYaff.Types.Flags",
        "SpinYaff.Types.Interfaces",
        "SpinYaff.Types.Interfaces.Events",
        "SpinYaff.Types.Interfaces.Services",
        "SpinYaff.Types.Models",
        "SpinYaff.Types.Navigation",
        "SpinYaff.Types.Notifications",
        "SpinYaff.Types.Objects",
        "SpinYaff.Types.Objects.Commands.Accounts",
        "SpinYaff.Types.Objects.Commands.Admin",
        "SpinYaff.Types.Objects.Commands.Posting",
        "SpinYaff.Types.Objects.Commands.Profiles",
        "SpinYaff.Types.Objects.Language",
        "SpinYaff.Types.Objects.Model",
        "SpinYaff.Types.Pages",
        "SpinYaff.Core.Extensibility",
        "SpinYaff.Core.Security.Authorization"
    ];

    /// <summary>
    /// The namespaces whose public types are not supported (listed in docs/extensions.md), except the types of
    /// <see cref="SupportedTypeNames"/>. Every namespace of the API assemblies is in one of the two lists.
    /// </summary>
    public static readonly HashSet<string> UnsupportedNamespaces =
    [
        "SpinYaff.Configuration",
        "SpinYaff.Configuration.Pattern",
        "SpinYaff.Core.BBCode",
        "SpinYaff.Core.BasePages",
        "SpinYaff.Core.Context",
        "SpinYaff.Core.Controllers",
        "SpinYaff.Core.Controllers.Modals",
        "SpinYaff.Core.Extensions",
        "SpinYaff.Core.Filters",
        "SpinYaff.Core.Helpers",
        "SpinYaff.Core.Hubs",
        "SpinYaff.Core.Model",
        "SpinYaff.Core.Notifications",
        "SpinYaff.Core.Pages",
        "SpinYaff.Core.Security",
        "SpinYaff.Core.Services",
        "SpinYaff.Core.Services.Admin",
        "SpinYaff.Core.Services.Localization",
        "SpinYaff.Core.Tasks",
        "SpinYaff.Core.Utilities",
        "SpinYaff.Core.Utilities.StringUtils",
        "SpinYaff.Data.EF",
        "SpinYaff.Data.EF.Migrations",
        "SpinYaff.Data.EF.Sqlite",
        "SpinYaff.Types",
        "SpinYaff.Types.EventProxies",
        "SpinYaff.Types.Exceptions",
        "SpinYaff.Types.Extensions",
        "SpinYaff.Types.Extensions.Data",
        "SpinYaff.Types.InputModels",
        "SpinYaff.Types.Interfaces.CheckForSpam",
        "SpinYaff.Types.Interfaces.Data",
        "SpinYaff.Types.Interfaces.Identity",
        "SpinYaff.Types.Interfaces.Tasks",
        "SpinYaff.Types.Modals",
        "SpinYaff.Types.Models.Identity",
        "SpinYaff.Web.BBCodes",
        "SpinYaff.Web.Extensions",
        "SpinYaff.Web.HtmlHelpers",
        "SpinYaff.Web.TagHelpers",
    ];

    /// <summary>
    /// The supported types in the other namespaces.
    /// </summary>
    public static readonly HashSet<string> SupportedTypeNames =
    [
        "SpinYaff.Configuration.BoardSettings",
        "SpinYaff.Core.BasePages.CustomForumPage",
        "SpinYaff.Core.BasePages.ForumPage",
        "SpinYaff.Core.Context.BoardContext",
        "SpinYaff.Core.Context.UserPageBase",
        "SpinYaff.Core.Extensions.HostingHostBuilderExtensions",
        "SpinYaff.Core.Extensions.IApplicationBuilderExtensions",
        "SpinYaff.Core.Extensions.IEndpointRouteBuilderExtensions",
        "SpinYaff.Core.Extensions.ServiceCollectionExtensionsExtensions",
        "SpinYaff.Core.Extensions.ServiceResultPageExtensions",
        "SpinYaff.Core.Security.ForumSecurityAttribute",
        "SpinYaff.Core.Security.IPageSecurityRule",
        "SpinYaff.Core.Security.PageSecurityContext",
        "SpinYaff.Core.Services.Admin.ISettingsAdminService",
        "SpinYaff.Core.Services.Admin.SaveBoardSettingsCommand",
        "SpinYaff.Core.Services.Localization.EmbeddedLanguageResourceSource",
        "SpinYaff.Core.Services.Localization.FileLanguageResourceSource",
        "SpinYaff.Types.EventProxies.MessageApprovedEvent",
        "SpinYaff.Types.EventProxies.PostPublishedEvent",
        "SpinYaff.Types.EventProxies.TopicDeletedEvent",
        "SpinYaff.Types.EventProxies.UserApprovedEvent",
        "SpinYaff.Types.EventProxies.UserDeletedEvent",
        "SpinYaff.Types.EventProxies.UserRegisteredEvent",
        "SpinYaff.Types.EventProxies.UserRolesChangedEvent",
        "SpinYaff.Types.Extensions.ForumActorExtensions",
        "SpinYaff.Types.Extensions.ServiceResultExtensions",
        "SpinYaff.Types.InputModels.EditProfileInputModel",
        "SpinYaff.Types.InputModels.PollEditInputModel",
        "SpinYaff.Types.Interfaces.Data.IEntity",
        "SpinYaff.Types.Interfaces.Data.IHaveID",
        "SpinYaff.Types.Modals.EditProfileDefinitionModal",
        "SpinYaff.Types.Modals.GroupMedalEditModal",
        "SpinYaff.Types.Modals.UserMedalEditModal",
        "SpinYaff.Types.Models.Identity.AspNetUsers",
        "SpinYaff.Types.Models.Identity.AspNetUsers`1",
        "SpinYaff.Web.HtmlHelpers.DisplayDateTimeHtmlHelper",
        "SpinYaff.Web.HtmlHelpers.IconHtmlHelper",
        "SpinYaff.Web.HtmlHelpers.LocalizedTextHtmlHelper",
        "SpinYaff.Web.HtmlHelpers.UserLinkHtmlHelper",
        "SpinYaff.Web.TagHelpers.AlertTagHelper",
        "SpinYaff.Web.TagHelpers.ButtonHelper",
        "SpinYaff.Web.TagHelpers.ForumPageLinkTagHelper",
        // the data of the extensions (50-15)
        "SpinYaff.Data.EF.ForumExtensionBuilderDataExtensions",
        "SpinYaff.Data.EF.IYafExtensionDbContextFactory`1",
        "SpinYaff.Data.EF.IYafUnitOfWork",
        "SpinYaff.Data.EF.YafExtensionDbContext",
        "SpinYaff.Data.EF.YafExtensionMigration",
        "SpinYaff.Data.EF.Sqlite.SqliteYafDesignTime"
    ];

    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>
    /// Gets the assemblies of the public API.
    /// </summary>
    public static Assembly[] Assemblies { get; } =
    [
        typeof(SpinYaff.Types.Interfaces.IServiceLocator).Assembly,
        typeof(SpinYaff.Configuration.BoardSettings).Assembly,
        typeof(SpinYaff.Core.BasePages.ForumPage).Assembly,
        typeof(SpinYaff.Web.TagHelpers.ButtonHelper).Assembly,
        typeof(SpinYaff.Data.EF.YafExtensionDbContext).Assembly,
        typeof(SpinYaff.Data.EF.Sqlite.SqliteYafDesignTime).Assembly
    ];

    /// <summary>
    /// Gets the supported types, sorted by name.
    /// </summary>
    public static IEnumerable<Type> SupportedTypes() =>
        Assemblies.SelectMany(a => a.GetExportedTypes()).Where(IsSupported).OrderBy(Name, StringComparer.Ordinal);

    public static bool IsForumType(Type type) => Assemblies.Contains(type.Assembly);

    public static bool IsSupported(Type type)
    {
        if (!type.IsVisible || type.Name.Contains('<') || type.Name.Contains('$'))
        {
            return false;
        }

        for (var t = type; t is not null; t = t.DeclaringType)
        {
            if (IsHidden(t))
            {
                return false;
            }
        }

        var outer = type;

        while (outer.DeclaringType is not null)
        {
            outer = outer.DeclaringType;
        }

        return SupportedNamespaces.Contains(outer.Namespace ?? string.Empty) || SupportedTypeNames.Contains(outer.FullName!);
    }

    /// <summary>
    /// Writes the public API as text.
    /// </summary>
    public static string Write()
    {
        var text = new StringBuilder();

        text.AppendLine("# The public API of SpinYaff (20-13 step 4). Generated by PublicApiTests: record it with YAF_RECORD_SNAPSHOTS=1.");

        foreach (var type in SupportedTypes())
        {
            text.AppendLine().Append(Header(type)).AppendLine();

            foreach (var member in Members(type).Order(StringComparer.Ordinal))
            {
                text.Append("    ").AppendLine(member);
            }
        }

        return text.ToString();
    }

    /// <summary>
    /// The forum types a supported type uses in its base types and the signatures of its visible members.
    /// </summary>
    public static IEnumerable<(string Member, Type Used)> ReferencedTypes(Type type)
    {
        var found = new List<(string, Type)>();

        void Add(string member, Type t)
        {
            if (t is null)
            {
                return;
            }

            if (t.HasElementType)
            {
                Add(member, t.GetElementType());
                return;
            }

            if (t.IsGenericParameter)
            {
                return;
            }

            if (t.IsGenericType && !t.IsGenericTypeDefinition)
            {
                foreach (var argument in t.GetGenericArguments())
                {
                    Add(member, argument);
                }

                Add(member, t.GetGenericTypeDefinition());
                return;
            }

            found.Add((member, t));
        }

        Add(" (base)", type.BaseType);

        foreach (var i in type.GetInterfaces())
        {
            Add(" (interface)", i);
        }

        foreach (var c in type.GetConstructors(Declared).Where(IsVisible))
        {
            foreach (var p in c.GetParameters()) { Add("..ctor", p.ParameterType); }
        }

        foreach (var m in type.GetMethods(Declared).Where(IsVisible).Where(m => !IsAccessor(type, m)))
        {
            Add("." + m.Name, m.ReturnType);
            foreach (var p in m.GetParameters()) { Add("." + m.Name, p.ParameterType); }
        }

        foreach (var p in type.GetProperties(Declared).Where(p => IsVisible(p.GetMethod) || IsVisible(p.SetMethod)).Where(p => !IsHidden(p)))
        {
            Add("." + p.Name, p.PropertyType);
            foreach (var i in p.GetIndexParameters()) { Add("." + p.Name, i.ParameterType); }
        }

        foreach (var f in type.GetFields(Declared).Where(f => (f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly) && !IsHidden(f)))
        {
            Add("." + f.Name, f.FieldType);
        }

        foreach (var e in type.GetEvents(Declared).Where(e => IsVisible(e.AddMethod) && !IsHidden(e)))
        {
            Add("." + e.Name, e.EventHandlerType);
        }

        return found;
    }

    public static string Name(Type type)
    {
        if (type.IsGenericParameter)
        {
            return type.Name;
        }

        if (type.IsByRef)
        {
            return Name(type.GetElementType()!);
        }

        if (type.IsArray)
        {
            return Name(type.GetElementType()!) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
        }

        if (type.IsPointer)
        {
            return Name(type.GetElementType()!) + "*";
        }

        if (Nullable.GetUnderlyingType(type) is { } underlying)
        {
            return Name(underlying) + "?";
        }

        var name = type.IsNested ? Name(type.DeclaringType!) + "." + type.Name : type.Namespace + "." + type.Name;
        var tick = name.IndexOf('`');

        if (tick >= 0)
        {
            name = name[..tick] + name[(name.IndexOf('.', tick) is var dot and >= 0 ? dot : name.Length)..];
        }

        if (!type.IsGenericType)
        {
            return name;
        }

        // the arguments of this type, without those of the declaring type
        var arguments = type.GetGenericArguments();
        var own = type.IsNested ? arguments.Skip(type.DeclaringType!.GetGenericArguments().Length).ToArray() : arguments;

        return own.Length == 0 ? name : name + "<" + string.Join(", ", own.Select(Name)) + ">";
    }

    private static string Header(Type type)
    {
        string kind;

        if (type.IsInterface)
        {
            kind = "interface";
        }
        else if (type.IsEnum)
        {
            kind = type.IsDefined(typeof(FlagsAttribute), false) ? "[Flags] enum" : "enum";
        }
        else if (type.IsValueType)
        {
            kind = "struct";
        }
        else if (typeof(Delegate).IsAssignableFrom(type))
        {
            kind = "delegate";
        }
        else if (type.IsAbstract && type.IsSealed)
        {
            kind = "static class";
        }
        else
        {
            kind = ClassModifier(type) + "class";
        }

        var bases = new List<string>();

        if (type.BaseType is not null && type.BaseType != typeof(object) && type.BaseType != typeof(ValueType)
            && type.BaseType != typeof(Enum) && !typeof(Delegate).IsAssignableFrom(type))
        {
            bases.Add(Name(type.BaseType));
        }

        if (!type.IsEnum && !typeof(Delegate).IsAssignableFrom(type))
        {
            bases.AddRange(type.GetInterfaces().Select(Name).Order(StringComparer.Ordinal));
        }

        return kind + " " + Name(type) + (bases.Count > 0 ? " : " + string.Join(", ", bases) : string.Empty);
    }

    private static IEnumerable<string> Members(Type type)
    {
        if (type.IsEnum)
        {
            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                yield return $"{field.Name} = {Convert.ToInt64(field.GetRawConstantValue())}";
            }

            yield break;
        }

        if (typeof(Delegate).IsAssignableFrom(type))
        {
            var invoke = type.GetMethod("Invoke")!;
            yield return $"{Name(invoke.ReturnType)} Invoke({Parameters(invoke)})";
            yield break;
        }

        foreach (var c in type.GetConstructors(Declared).Where(IsVisible))
        {
            yield return $"{Access(c)}ctor({Parameters(c)})";
        }

        foreach (var m in type.GetMethods(Declared).Where(IsVisible).Where(m => !IsAccessor(type, m)))
        {
            var generic = m.IsGenericMethodDefinition ? "<" + string.Join(", ", m.GetGenericArguments().Select(a => a.Name)) + ">" : string.Empty;
            yield return $"{Access(m)}{Modifiers(type, m)}{Name(m.ReturnType)} {m.Name}{generic}({Parameters(m)})";
        }

        foreach (var p in type.GetProperties(Declared).Where(p => (IsVisible(p.GetMethod) || IsVisible(p.SetMethod)) && !IsHidden(p)))
        {
            var accessor = (IsVisible(p.GetMethod) ? p.GetMethod : p.SetMethod)!;
            var index = p.GetIndexParameters();
            var name = index.Length == 0 ? p.Name : "this[" + string.Join(", ", index.Select(i => Name(i.ParameterType) + " " + i.Name)) + "]";
            var get = Getter(p);
            var set = Setter(p);
            yield return $"{Access(accessor)}{Modifiers(type, accessor)}{Name(p.PropertyType)} {name} {{ {get}{set}}}";
        }

        foreach (var f in type.GetFields(Declared).Where(f => (f.IsPublic || f.IsFamily || f.IsFamilyOrAssembly) && !IsHidden(f)))
        {
            var modifiers = FieldModifiers(f);
            var value = f.IsLiteral ? " = " + f.GetRawConstantValue() : string.Empty;
            yield return $"{(f.IsPublic ? string.Empty : "protected ")}{modifiers}{Name(f.FieldType)} {f.Name}{value}";
        }

        foreach (var e in type.GetEvents(Declared).Where(e => IsVisible(e.AddMethod) && !IsHidden(e)))
        {
            yield return $"{Access(e.AddMethod!)}event {Name(e.EventHandlerType!)} {e.Name}";
        }
    }

    private static string Parameters(MethodBase method) =>
        string.Join(
            ", ",
            method.GetParameters().Select(
                p => (p.IsDefined(typeof(ParamArrayAttribute), false) ? "params " : string.Empty)
                     + ByRef(p)
                     + Name(p.ParameterType) + " " + p.Name + (p.IsOptional ? " = default" : string.Empty)));

    private static string ClassModifier(Type type)
    {
        if (type.IsAbstract)
        {
            return "abstract ";
        }

        return type.IsSealed ? "sealed " : string.Empty;
    }

    private static string Getter(PropertyInfo property)
    {
        if (!IsVisible(property.GetMethod))
        {
            return string.Empty;
        }

        return property.GetMethod!.IsFamily ? "protected get; " : "get; ";
    }

    private static string Setter(PropertyInfo property)
    {
        if (!IsVisible(property.SetMethod))
        {
            return string.Empty;
        }

        var access = property.SetMethod!.IsFamily ? "protected " : string.Empty;
        var init = property.SetMethod.ReturnParameter.GetRequiredCustomModifiers().Any(t => t.Name == "IsExternalInit");

        return access + (init ? "init; " : "set; ");
    }

    private static string FieldModifiers(FieldInfo field)
    {
        if (field.IsLiteral)
        {
            return "const ";
        }

        return (field.IsStatic ? "static " : string.Empty) + (field.IsInitOnly ? "readonly " : string.Empty);
    }

    private static string ByRef(ParameterInfo parameter)
    {
        if (!parameter.ParameterType.IsByRef)
        {
            return string.Empty;
        }

        if (parameter.IsOut)
        {
            return "out ";
        }

        return parameter.IsIn ? "in " : "ref ";
    }

    private static string Access(MethodBase method) => method.IsPublic ? string.Empty : "protected ";

    private static string Modifiers(Type type, MethodInfo method)
    {
        if (method.IsStatic)
        {
            return "static ";
        }

        if (type.IsInterface)
        {
            return method.IsAbstract ? string.Empty : "default ";
        }

        if (method.IsAbstract)
        {
            return "abstract ";
        }

        if (method.IsVirtual && !method.IsFinal)
        {
            return method.GetBaseDefinition() != method ? "override " : "virtual ";
        }

        return method.GetBaseDefinition() != method ? "sealed override " : string.Empty;
    }

    private static bool IsAccessor(Type type, MethodInfo method) =>
        method.IsSpecialName && (type.GetProperties(Declared).Any(p => p.GetMethod == method || p.SetMethod == method)
                                 || type.GetEvents(Declared).Any(e => e.AddMethod == method || e.RemoveMethod == method));

    private static bool IsVisible(MethodBase method) =>
        method is not null && (method.IsPublic || method.IsFamily || method.IsFamilyOrAssembly) && !method.Name.Contains('<')
        && !IsHidden(method);

    private static bool IsHidden(MemberInfo member) =>
        member.GetCustomAttributesData().Any(
            a => a.AttributeType == typeof(EditorBrowsableAttribute) && a.ConstructorArguments.Count == 1
                 && (int)a.ConstructorArguments[0].Value! == (int)EditorBrowsableState.Never);
}
