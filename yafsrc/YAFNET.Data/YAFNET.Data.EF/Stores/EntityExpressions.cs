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

namespace YAF.Data.EF.Stores;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;

using ServiceStack.OrmLite;

/// <summary>
/// The translation of the OrmLite expressions the callers pass to the stores (50-06):
/// the member initializations of <c>UpdateOnly</c>/<c>UpdateAdd</c> (<c>() =&gt; new T { A = a }</c>) to the setters of
/// <c>ExecuteUpdate</c>, and the OrmLite helpers in criteria (<c>Sql.In</c>) to LINQ.
/// </summary>
internal static class EntityExpressions
{
    private readonly static MethodInfo EnumerableContains = typeof(Enumerable).GetMethods()
        .Single(m => m.Name == nameof(Enumerable.Contains) && m.GetParameters().Length == 2);

    /// <summary>
    /// The assignments of a member initialization: the properties and their values (evaluated).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="fields">The member initialization, <c>() =&gt; new T { A = a }</c>.</param>
    /// <returns>The properties and values.</returns>
    public static List<(PropertyInfo Property, object Value)> Assignments<T>(Expression<Func<T>> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);

        var body = fields.Body;

        while (body is UnaryExpression { NodeType: ExpressionType.Convert } convert)
        {
            body = convert.Operand;
        }

        if (body is not MemberInitExpression init)
        {
            throw new NotSupportedException($"The update fields must be a member initialization (() => new {typeof(T).Name} {{ ... }}): {fields}");
        }

        return
        [
            .. init.Bindings.Select(
                binding => binding is MemberAssignment { Member: PropertyInfo property } assignment
                               ? (property, Evaluate(assignment.Expression))
                               : throw new NotSupportedException($"Only property assignments can be updated: {binding}"))
        ];
    }

    /// <summary>
    /// The setters of <c>ExecuteUpdate</c> for a member initialization: <c>UpdateOnly</c> sets the values,
    /// <c>UpdateAdd</c> adds them to the numeric columns (<c>Count = Count + 1</c>) and sets the others, as OrmLite
    /// does. The key and generated properties are skipped (OrmLite skips the primary key and auto increment fields).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entityType">The entity type of the model.</param>
    /// <param name="fields">The member initialization.</param>
    /// <param name="add">Whether the numeric values are added.</param>
    /// <returns>The setters, or <see langword="null"/> when nothing is updated.</returns>
    public static Action<UpdateSettersBuilder<T>> Setters<T>(IEntityType entityType, Expression<Func<T>> fields, bool add)
        where T : class
    {
        var setters = Assignments(fields)
            .Select(a => (a.Property, a.Value, Model: entityType.FindProperty(a.Property)))
            .Where(a => a.Model != null && !a.Model.IsKey() && a.Model.ValueGenerated != ValueGenerated.OnAdd)
            .ToList();

        if (setters.Count == 0)
        {
            return null;
        }

        return builder =>
        {
            foreach (var (property, value, _) in setters)
            {
                if (add && IsNumeric(property.PropertyType))
                {
                    SetterMethods<T>.ExpressionSetter.MakeGenericMethod(property.PropertyType).Invoke(
                        builder,
                        [Selector<T>(property), AddValue<T>(property, value)]);
                }
                else
                {
                    SetterMethods<T>.ValueSetter.MakeGenericMethod(property.PropertyType).Invoke(builder, [Selector<T>(property), value]);
                }
            }
        };
    }

    /// <summary>
    /// The setters of <c>ExecuteUpdate</c> that write every column of an entity (except the keys and the generated
    /// columns): the update of OrmLite's <c>Upsert</c>.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entityType">The entity type of the model.</param>
    /// <param name="entity">The entity.</param>
    /// <returns>The setters.</returns>
    public static Action<UpdateSettersBuilder<T>> AllColumns<T>(IEntityType entityType, T entity)
        where T : class
    {
        var properties = entityType.GetProperties()
            .Where(p => !p.IsKey() && p.ValueGenerated != ValueGenerated.OnAdd && p.PropertyInfo != null)
            .Select(p => p.PropertyInfo)
            .ToList();

        return builder =>
        {
            foreach (var property in properties)
            {
                SetterMethods<T>.ValueSetter.MakeGenericMethod(property.PropertyType)
                    .Invoke(builder, [Selector<T>(property), property.GetValue(entity)]);
            }
        };
    }

    /// <summary>
    /// The criteria with the OrmLite helpers translated: <c>Sql.In(x.A, list)</c> becomes <c>list.Contains(x.A)</c>.
    /// </summary>
    /// <typeparam name="TDelegate">The expression type.</typeparam>
    /// <param name="criteria">The criteria.</param>
    /// <returns>The criteria EF translates.</returns>
    public static Expression<TDelegate> ForEf<TDelegate>(Expression<TDelegate> criteria)
    {
        return criteria == null ? null : (Expression<TDelegate>)new OrmLiteHelperRewriter().Visit(criteria);
    }

    /// <summary>
    /// The criteria <c>e =&gt; e.BoardID == boardId</c> (OrmLite's <c>Where<T>(new { BoardID = boardId })</c>), for
    /// nullable board ids as well.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="boardId">The board id.</param>
    /// <returns>The criteria.</returns>
    public static Expression<Func<T, bool>> BoardIs<T>(int boardId)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        var property = Expression.Property(parameter, "BoardID");

        return Expression.Lambda<Func<T, bool>>(
            Expression.Equal(property, Expression.Convert(Parameter(boardId), property.Type)),
            parameter);
    }

    /// <summary>
    /// The entity of an outer join, as OrmLite's <c>SelectMulti</c> gives it: without a joined row, a new entity
    /// with the default value of its type in every mapped column (also where the constructor sets another value).
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="context">The context (its model).</param>
    /// <param name="entity">The joined entity, <see langword="null"/> without a joined row.</param>
    /// <returns>The entity.</returns>
    public static T OrEmptyRow<T>(this DbContext context, T entity)
        where T : class, new()
    {
        if (entity != null)
        {
            return entity;
        }

        var empty = new T();

        foreach (var property in context.Model.FindEntityType(typeof(T))!.GetProperties())
        {
            if (property.PropertyInfo is { CanWrite: true } info)
            {
                info.SetValue(empty, info.PropertyType.IsValueType ? Activator.CreateInstance(info.PropertyType) : null);
            }
        }

        return empty;
    }

    /// <summary>
    /// The page of OrmLite's <c>Page(pageIndex + 1, pageSize)</c>: <paramref name="pageSize"/> rows after
    /// <paramref name="pageIndex"/> pages, every row when one of them is <see langword="null"/>. Order the query first.
    /// </summary>
    /// <typeparam name="T">The row type.</typeparam>
    /// <param name="query">The ordered query.</param>
    /// <param name="pageIndex">The zero based page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The query of the page.</returns>
    public static IQueryable<T> OrmLitePage<T>(this IQueryable<T> query, int? pageIndex, int? pageSize)
    {
        if (!pageIndex.HasValue || !pageSize.HasValue)
        {
            return query;
        }

        // SqlExpressionExtensions.Page: a page size of 0 is refused, a page before the first is the first, a huge
        // page does not overflow
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize.Value);

        var skip = (int)Math.Min(Math.Max(pageIndex.Value, 0L) * pageSize.Value, int.MaxValue);

        return query.Skip(skip).Take(pageSize.Value);
    }

    /// <summary>
    /// The criteria of an OrmLite join (one parameter per table, <c>Where&lt;T1, T2, T3&gt;</c>) on the rows of a LINQ
    /// join: each parameter becomes the member of the row that holds its table. The OrmLite helpers are translated
    /// (<see cref="ForEf{TDelegate}"/>).
    /// </summary>
    /// <typeparam name="TRow">The row of the join.</typeparam>
    /// <typeparam name="T1">The first table.</typeparam>
    /// <typeparam name="T2">The second table.</typeparam>
    /// <typeparam name="T3">The third table.</typeparam>
    /// <param name="query">The query.</param>
    /// <param name="criteria">The criteria.</param>
    /// <param name="table1">The first table of a row.</param>
    /// <param name="table2">The second table of a row.</param>
    /// <param name="table3">The third table of a row.</param>
    /// <returns>The filtered query.</returns>
    public static IQueryable<TRow> WhereJoined<TRow, T1, T2, T3>(
        this IQueryable<TRow> query,
        Expression<Func<T1, T2, T3, bool>> criteria,
        Expression<Func<TRow, T1>> table1,
        Expression<Func<TRow, T2>> table2,
        Expression<Func<TRow, T3>> table3)
    {
        var row = Expression.Parameter(typeof(TRow), "row");
        var translated = ForEf(criteria);

        var body = translated.Body;

        body = ReplacingExpressionVisitor.Replace(
            translated.Parameters[0],
            ReplacingExpressionVisitor.Replace(table1.Parameters[0], row, table1.Body),
            body);
        body = ReplacingExpressionVisitor.Replace(
            translated.Parameters[1],
            ReplacingExpressionVisitor.Replace(table2.Parameters[0], row, table2.Body),
            body);
        body = ReplacingExpressionVisitor.Replace(
            translated.Parameters[2],
            ReplacingExpressionVisitor.Replace(table3.Parameters[0], row, table3.Body),
            body);

        return query.Where(Expression.Lambda<Func<TRow, bool>>(body, row));
    }

    /// <summary>
    /// The criteria <c>e =&gt; ids.Contains(e.Key)</c> of the single primary key.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="entityType">The entity type of the model.</param>
    /// <param name="ids">The key values.</param>
    /// <returns>The criteria.</returns>
    public static Expression<Func<T, bool>> KeyIn<T>(IEntityType entityType, IEnumerable ids)
    {
        var key = entityType.FindPrimaryKey()?.Properties is [var single] ? single : throw new NotSupportedException(
            $"{typeof(T).Name} has no single primary key.");

        var values = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(key.ClrType))!;

        foreach (var id in ids)
        {
            values.Add(Convert.ChangeType(id, Nullable.GetUnderlyingType(key.ClrType) ?? key.ClrType, System.Globalization.CultureInfo.InvariantCulture));
        }

        var parameter = Expression.Parameter(typeof(T), "e");

        return Expression.Lambda<Func<T, bool>>(
            Expression.Call(
                EnumerableContains.MakeGenericMethod(key.ClrType),
                Parameter(values),
                Expression.Property(parameter, key.PropertyInfo!)),
            parameter);
    }

    /// <summary>
    /// A value as a parameter of the query (a field of a constant, as a closure): the value is not written into the
    /// SQL text.
    /// </summary>
    /// <typeparam name="TValue">The value type.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The expression of the parameter.</returns>
    public static Expression Parameter<TValue>(TValue value)
    {
        return Expression.Field(Expression.Constant(new System.Runtime.CompilerServices.StrongBox<TValue>(value)), "Value");
    }

    private static Expression Parameter(IList values)
    {
        var boxType = typeof(System.Runtime.CompilerServices.StrongBox<>).MakeGenericType(values.GetType());

        return Expression.Field(Expression.Constant(Activator.CreateInstance(boxType, values)), "Value");
    }

    private static object Evaluate(Expression expression)
    {
        return expression is ConstantExpression constant
                   ? constant.Value
                   : Expression.Lambda(expression).Compile().DynamicInvoke();
    }

    private static LambdaExpression Selector<T>(PropertyInfo property)
    {
        var parameter = Expression.Parameter(typeof(T), "e");

        return Expression.Lambda(Expression.Property(parameter, property), parameter);
    }

    /// <summary>
    /// <c>e =&gt; e.A + value</c>, computed in the type of the property (byte and short through int).
    /// </summary>
    private static LambdaExpression AddValue<T>(PropertyInfo property, object value)
    {
        var parameter = Expression.Parameter(typeof(T), "e");
        var type = property.PropertyType;
        var underlying = Nullable.GetUnderlyingType(type) ?? type;
        var computeType = underlying == typeof(byte) || underlying == typeof(short) || underlying == typeof(sbyte) ||
                          underlying == typeof(ushort)
                              ? typeof(int)
                              : underlying;

        if (computeType != underlying || Nullable.GetUnderlyingType(type) != null)
        {
            computeType = Nullable.GetUnderlyingType(type) != null ? typeof(Nullable<>).MakeGenericType(computeType) : computeType;
        }

        var left = Expression.Convert(Expression.Property(parameter, property), computeType);
        var right = Expression.Convert(Expression.Constant(value, type), computeType);

        return Expression.Lambda(Expression.Convert(Expression.Add(left, right), type), parameter);
    }

    private static bool IsNumeric(Type type)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;

        return !type.IsEnum && Type.GetTypeCode(type) is TypeCode.Byte or TypeCode.SByte or TypeCode.Int16
                   or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32 or TypeCode.Int64 or TypeCode.UInt64
                   or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;
    }

    /// <summary>
    /// Rewrites <c>Sql.In(value, list)</c> to <c>list.Contains(value)</c>.
    /// </summary>
    private sealed class OrmLiteHelperRewriter : ExpressionVisitor
    {
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            // string.Contains/StartsWith/EndsWith(char): the string overload, which the providers translate
            if (node.Method.DeclaringType == typeof(string) && node.Object != null &&
                node.Method.Name is nameof(string.Contains) or nameof(string.StartsWith) or nameof(string.EndsWith) &&
                node.Arguments is [{ Type: var charType } argument] && charType == typeof(char))
            {
                return Expression.Call(
                    this.Visit(node.Object),
                    typeof(string).GetMethod(node.Method.Name, [typeof(string)])!,
                    Expression.Call(this.Visit(argument), typeof(char).GetMethod(nameof(char.ToString), Type.EmptyTypes)!));
            }

            if (node.Method.DeclaringType != typeof(Sql))
            {
                return base.VisitMethodCall(node);
            }

            if (node.Method.Name != nameof(Sql.In) || node.Arguments.Count != 2)
            {
                throw new NotSupportedException($"The OrmLite helper {node.Method.Name} is not translated for EF: {node}");
            }

            var value = this.Visit(node.Arguments[0]);
            var list = Evaluate(node.Arguments[1]);

            if (list is not IEnumerable items || list is string)
            {
                throw new NotSupportedException($"Sql.In with a sub query is not translated for EF: {node}");
            }

            var itemType = value.Type;
            var typed = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType))!;

            // Sql.In(x, list) with a list binds to the params overload: the list is the only item (OrmLite flattens it)
            foreach (var item in items)
            {
                if (item is IEnumerable nested and not string)
                {
                    foreach (var value2 in nested)
                    {
                        typed.Add(value2);
                    }
                }
                else
                {
                    typed.Add(item);
                }
            }

            return Expression.Call(EnumerableContains.MakeGenericMethod(itemType), Parameter(typed), value);
        }
    }
}

/// <summary>
/// The <c>SetProperty</c> methods of <see cref="UpdateSettersBuilder{T}"/>: with a value and with an expression.
/// </summary>
/// <typeparam name="T">The entity type.</typeparam>
// one pair of methods per entity type is the intent (S2743)
#pragma warning disable S2743
internal static class SetterMethods<T>
    where T : class
{
    /// <summary>
    /// Gets <c>SetProperty&lt;TProperty&gt;(Expression&lt;Func&lt;T, TProperty&gt;&gt;, TProperty)</c>.
    /// </summary>
    public static MethodInfo ValueSetter { get; } = Find(expression: false);

    /// <summary>
    /// Gets <c>SetProperty&lt;TProperty&gt;(Expression&lt;Func&lt;T, TProperty&gt;&gt;, Expression&lt;Func&lt;T, TProperty&gt;&gt;)</c>.
    /// </summary>
    public static MethodInfo ExpressionSetter { get; } = Find(expression: true);

#pragma warning restore S2743

    private static MethodInfo Find(bool expression)
    {
        return typeof(UpdateSettersBuilder<T>).GetMethods().Single(
            m =>
            {
                if (m.Name != nameof(UpdateSettersBuilder<T>.SetProperty) || !m.IsGenericMethodDefinition ||
                    m.GetGenericArguments().Length != 1)
                {
                    return false;
                }

                var parameters = m.GetParameters();

                if (parameters.Length != 2 || !IsExpressionOfFunc(parameters[0].ParameterType))
                {
                    return false;
                }

                return expression ? IsExpressionOfFunc(parameters[1].ParameterType) : parameters[1].ParameterType.IsGenericParameter;
            });
    }

    private static bool IsExpressionOfFunc(Type type)
    {
        return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Expression<>) &&
               type.GetGenericArguments()[0] is { IsGenericType: true } func &&
               func.GetGenericTypeDefinition() == typeof(Func<,>);
    }
}
