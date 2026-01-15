using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// MySQL 查询条件构建器（内部辅助类）
/// 封装 WHERE/ORDER BY/LIMIT/SKIP/SELECT 等子句的构建逻辑
/// </summary>
internal class MySqlConditionBuilder
{
    /// <summary>
    /// WHERE 子句的条件列表
    /// </summary>
    internal List<string> Conditions = new List<string>();

    /// <summary>
    /// SQL 参数字典（参数名 → 参数值）
    /// </summary>
    internal Dictionary<string, object> Parameters = new Dictionary<string, object>();

    /// <summary>
    /// ORDER BY 子句的排序字段列表
    /// </summary>
    internal List<string> OrderBy = new List<string>();

    /// <summary>
    /// SELECT 子句的字段列表
    /// </summary>
    internal List<string> SelectFields = new List<string>();

    /// <summary>
    /// 分页跳过的记录数
    /// </summary>
    internal int Skip = 0;

    /// <summary>
    /// 分页返回的最大记录数
    /// </summary>
    internal int Limit = 0;

    /// <summary>
    /// 参数索引（用于生成唯一参数名，避免冲突）
    /// </summary>
    private int _paramIndex = 0;

    /// <summary>
    /// 添加单个条件（自动生成唯一参数名）
    /// </summary>
    /// <param name="conditionTemplate">条件模板（{} 为参数占位符）</param>
    /// <param name="value">参数值</param>
    internal void AddCondition(string conditionTemplate, object value)
    {
        if (string.IsNullOrEmpty(conditionTemplate)) return;

        var paramName = $"@param{_paramIndex++}";
        var condition = conditionTemplate.Replace("{}", paramName);
        Conditions.Add(condition);

        // 非 DBNull 值才添加到参数（避免无效参数）
        if (value != DBNull.Value)
        {
            Parameters[paramName] = value;
        }
    }

    /// <summary>
    /// 添加 IN/NOT IN 条件
    /// </summary>
    /// <param name="key">字段名</param>
    /// <param name="values">值列表</param>
    /// <param name="isIn">true=IN 条件，false=NOT IN 条件</param>
    internal void AddInCondition(string key, IEnumerable values, bool isIn)
    {
        var valueList = values.Cast<object>().ToList();
        if (valueList.Count == 0) return;

        var paramNames = new List<string>();
        foreach (var value in valueList)
        {
            var paramName = $"@param{_paramIndex++}";
            paramNames.Add(paramName);
            Parameters[paramName] = value;
        }

        var inClause = string.Join(",", paramNames);
        Conditions.Add($"{key} {(isIn ? "IN" : "NOT IN")} ({inClause})");
    }

    /// <summary>
    /// 添加排序条件
    /// </summary>
    /// <param name="key">排序字段名</param>
    /// <param name="isAsc">true=升序，false=降序</param>
    internal void AddOrderBy(string key, bool isAsc)
    {
        if (!string.IsNullOrEmpty(key))
        {
            OrderBy.Add($"{key} {(isAsc ? "ASC" : "DESC")}");
        }
    }

    /// <summary>
    /// 添加查询字段（自动去重）
    /// </summary>
    /// <param name="field">字段名</param>
    internal void AddSelectField(string field)
    {
        if (!string.IsNullOrEmpty(field) && !SelectFields.Contains(field))
        {
            SelectFields.Add(field);
        }
    }

    /// <summary>
    /// 构建 WHERE 子句（无则返回空字符串）
    /// </summary>
    /// <returns>完整的 WHERE 子句（如：WHERE name = @param0 AND age > @param1）</returns>
    internal string BuildWhereClause()
    {
        return Conditions.Count > 0 ? $"WHERE {string.Join(" AND ", Conditions)}" : "";
    }

    /// <summary>
    /// 构建 ORDER BY 子句（无则返回空字符串）
    /// </summary>
    /// <returns>完整的 ORDER BY 子句（如：ORDER BY name ASC, age DESC）</returns>
    internal string BuildOrderByClause()
    {
        return OrderBy.Count > 0 ? $"ORDER BY {string.Join(", ", OrderBy)}" : "";
    }

    /// <summary>
    /// 构建 SELECT 子句（无则返回空字符串）
    /// </summary>
    /// <returns>查询字段列表（如：id, name, age）</returns>
    internal string BuildSelectClause()
    {
        return SelectFields.Count > 0 ? string.Join(", ", SelectFields) : "";
    }

    /// <summary>
    /// 构建 LIMIT 子句（无则返回空字符串）
    /// </summary>
    /// <returns>完整的 LIMIT 子句（如：LIMIT 0, 10）</returns>
    internal string BuildLimitClause()
    {
        if (Limit <= 0) return "";
        return $"LIMIT {Skip}, {Limit}";
    }

    /// <summary>
    /// 获取参数字典（返回副本，避免外部修改）
    /// </summary>
    /// <returns>参数名 → 参数值的字典</returns>
    internal Dictionary<string, object> GetParameters()
    {
        return new Dictionary<string, object>(Parameters);
    }
}