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

namespace SpinYaff.Data.EF.Infrastructure;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;

using Microsoft.EntityFrameworkCore.Diagnostics;

/// <summary>
/// The null semantics of OrmLite (SQL) on the EF queries (50-07). EF compares with C# semantics: <c>x.A != 10</c>
/// includes the rows where <c>A</c> is null. OrmLite writes <c>A &lt;&gt; 10</c>, which excludes them. A null value
/// compares with <c>IS NULL</c>/<c>IS NOT NULL</c> in both, so <c>UseRelationalNulls()</c> (which compares a null
/// parameter with <c>=</c>) is not the same either. The interceptor adds the null checks of the columns instead:
/// <list type="bullet">
/// <item><c>column != value</c> (and <c>!(column == value)</c>) becomes <c>column != null &amp;&amp; column != value</c>;</item>
/// <item><c>column1 == column2</c> becomes <c>column1 != null &amp;&amp; column2 != null &amp;&amp; column1 == column2</c>.</item>
/// </list>
/// A "column" is any nullable or string expression that reads a row (a column, or a computation such as
/// <c>(x.Flags &amp; 8)</c> with <c>Flags</c> nullable, 50-08), or a value-type column of a row.
/// A comparison with the constant <c>null</c> is not changed. EF drops the checks of the columns it knows are not
/// null; the column of an outer join keeps it, as in OrmLite.
/// </summary>
internal sealed class OrmLiteNullSemanticsInterceptor : IQueryExpressionInterceptor
{
    /// <summary>
    /// Gets the instance.
    /// </summary>
    public static OrmLiteNullSemanticsInterceptor Instance { get; } = new();

    /// <inheritdoc />
    public Expression QueryCompilationStarting(Expression queryExpression, QueryExpressionEventData eventData)
    {
        return new Rewriter().Visit(queryExpression);
    }

    /// <summary>
    /// Adds the null checks.
    /// </summary>
    internal sealed class Rewriter : ExpressionVisitor
    {
        private readonly HashSet<ParameterExpression> lambdaParameters = [];

        /// <inheritdoc />
        protected override Expression VisitLambda<T>(Expression<T> node)
        {
            this.lambdaParameters.UnionWith(node.Parameters);

            return base.VisitLambda(node);
        }

        /// <inheritdoc />
        protected override Expression VisitUnary(UnaryExpression node)
        {
            return node is { NodeType: ExpressionType.Not, Operand: BinaryExpression { NodeType: ExpressionType.Equal } equal }
                       ? this.VisitBinary(Expression.NotEqual(equal.Left, equal.Right))
                       : base.VisitUnary(node);
        }

        /// <inheritdoc />
        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (node.NodeType is not (ExpressionType.NotEqual or ExpressionType.Equal))
            {
                return base.VisitBinary(node);
            }

            var left = this.Visit(node.Left);
            var right = this.Visit(node.Right);
            var comparison = node.Update(left, node.Conversion, right);

            if (IsNullConstant(left) || IsNullConstant(right))
            {
                return comparison;
            }

            var leftColumn = this.Column(left);
            var rightColumn = this.Column(right);

            if (node.NodeType == ExpressionType.Equal && (leftColumn == null || rightColumn == null))
            {
                // a column and a value: the same in C# and SQL (a null value is IS NULL in both)
                return comparison;
            }

            Expression result = comparison;

            foreach (var column in new[] { rightColumn, leftColumn }.Where(c => c != null))
            {
                result = Expression.AndAlso(NotNull(column), result);
            }

            return result;
        }

        private static bool IsNullConstant(Expression expression)
        {
            while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert)
            {
                expression = convert.Operand;
            }

            return expression is ConstantExpression { Value: null };
        }

        private static Expression NotNull(Expression column)
        {
            if (column.Type.IsValueType && Nullable.GetUnderlyingType(column.Type) == null)
            {
                column = Expression.Convert(column, typeof(Nullable<>).MakeGenericType(column.Type));
            }

            return Expression.NotEqual(column, Expression.Constant(null, column.Type));
        }

        /// <summary>
        /// The side of a comparison that is a value of the row (not a parameter): a value that can be null (a column
        /// or an expression of the columns), or a column of a value type (null in an outer join).
        /// </summary>
        private Expression Column(Expression expression)
        {
            while (expression is UnaryExpression { NodeType: ExpressionType.Convert or ExpressionType.ConvertChecked } convert)
            {
                expression = convert.Operand;
            }

            if (expression.Type == typeof(string) || Nullable.GetUnderlyingType(expression.Type) != null)
            {
                return this.ReferencesRow(expression) ? expression : null;
            }

            return expression is MemberExpression { Member: System.Reflection.PropertyInfo } member &&
                   member.Type.IsValueType && this.ReferencesRow(member)
                       ? member
                       : null;
        }

        /// <summary>
        /// Whether the expression reads a parameter of a lambda of the query (a row).
        /// </summary>
        private bool ReferencesRow(Expression expression)
        {
            var finder = new ParameterFinder(this.lambdaParameters);

            finder.Visit(expression);

            return finder.Found;
        }
    }

    /// <summary>
    /// Finds a parameter of the lambdas.
    /// </summary>
    /// <param name="parameters">The parameters of the lambdas.</param>
    private sealed class ParameterFinder(HashSet<ParameterExpression> parameters) : ExpressionVisitor
    {
        /// <summary>
        /// Gets a value indicating whether a parameter was found.
        /// </summary>
        public bool Found { get; private set; }

        /// <inheritdoc />
        protected override Expression VisitParameter(ParameterExpression node)
        {
            this.Found |= parameters.Contains(node);

            return node;
        }
    }
}
