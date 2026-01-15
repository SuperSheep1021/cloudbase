using MySqlConnector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema; // 新增：引入Column特性
using System.Data;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// MySQL 通用查询类（.NET Core 3.1 适配，链式调用风格）
/// 核心特性：
/// 1. 对齐 LeanCloud LCQuery 接口，降低迁移成本
/// 2. 支持 [Column] 特性的字段名映射（实体属性 ↔ 数据库字段）
/// 3. 健壮的类型转换（int→long、string→DateTime、可空类型等）
/// 4. 修复 IN/NOT IN 重载歧义、字段映射失败等核心问题
/// 5. 支持组合查询（AND/OR）、分页、排序、条件筛选
/// 6. 单个字段映射失败不影响整体查询，提升容错性
/// </summary>
/// <typeparam name="T">要映射的实体类型（需有无参构造函数）</typeparam>
public class MySqlQuery<T> where T : new()
{
    /// <summary>
    /// 数据库表名（与实体映射的表）
    /// </summary>
    public string TableName { get; private set; }

    /// <summary>
    /// 查询条件构建器（封装 WHERE/ORDER BY/LIMIT/SKIP/SELECT 等子句）
    /// </summary>
    internal MySqlConditionBuilder Condition { get; } = new MySqlConditionBuilder();

    #region 构造函数
    /// <summary>
    /// 构造函数（指定自定义连接字符串）
    /// </summary>
    /// <param name="tableName">数据库表名（不能为空）</param>
    /// <param name="connectionString">数据库连接字符串（不能为空）</param>
    /// <exception cref="ArgumentNullException">表名/连接字符串为空时抛出</exception>
    public MySqlQuery(string tableName )
    {
        TableName = tableName ?? throw new ArgumentNullException(nameof(tableName), "数据库表名不能为空");
    }
    #endregion

    #region 条件筛选方法（对齐 LeanCloud LCQuery 接口）
    /// <summary>
    /// 添加等于条件（key = value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（自动处理 null/DBNull）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereEqualTo(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} = {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加不等于条件（key != value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（自动处理 null/DBNull）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereNotEqualTo(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} != {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加 IN 条件（key IN (values)）
    /// 修复：显式指定 IEnumerable 参数，解决重载歧义问题
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="values">值列表（不能为空集合）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/值列表为空时抛出</exception>
    public MySqlQuery<T> WhereContainedIn(string key, IEnumerable values)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (values == null || !values.Cast<object>().Any()) throw new ArgumentNullException(nameof(values), "IN条件值列表不能为空");

        Condition.AddInCondition(key, values, isIn: true);
        return this;
    }

    /// <summary>
    /// 添加 NOT IN 条件（key NOT IN (values)）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="values">值列表（不能为空集合）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/值列表为空时抛出</exception>
    public MySqlQuery<T> WhereNotContainedIn(string key, IEnumerable values)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (values == null || !values.Cast<object>().Any()) throw new ArgumentNullException(nameof(values), "NOT IN条件值列表不能为空");

        Condition.AddInCondition(key, values, isIn: false);
        return this;
    }

    /// <summary>
    /// 添加大于条件（key > value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（数字/日期类型）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereGreaterThan(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} > {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加大于等于条件（key >= value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（数字/日期类型）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereGreaterThanOrEqualTo(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} >= {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加小于条件（key < value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（数字/日期类型）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereLessThan(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} < {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加小于等于条件（key <= value）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="value">匹配值（数字/日期类型）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereLessThanOrEqualTo(string key, object value)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} <= {{}}", value);
        return this;
    }

    /// <summary>
    /// 添加字段非空条件（key IS NOT NULL）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereExists(string key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} IS NOT NULL", DBNull.Value);
        return this;
    }

    /// <summary>
    /// 添加字段为空条件（key IS NULL）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> WhereDoesNotExist(string key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        Condition.AddCondition($"{key} IS NULL", DBNull.Value);
        return this;
    }

    /// <summary>
    /// 添加前缀匹配条件（key LIKE 'prefix%'）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="prefix">前缀字符串（不能为空）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/前缀为空时抛出</exception>
    public MySqlQuery<T> WhereStartsWith(string key, string prefix)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (prefix == null) throw new ArgumentNullException(nameof(prefix), "前缀字符串不能为空");

        Condition.AddCondition($"{key} LIKE {{}}", $"{prefix}%");
        return this;
    }

    /// <summary>
    /// 添加后缀匹配条件（key LIKE '%suffix'）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="suffix">后缀字符串（不能为空）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/后缀为空时抛出</exception>
    public MySqlQuery<T> WhereEndsWith(string key, string suffix)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (suffix == null) throw new ArgumentNullException(nameof(suffix), "后缀字符串不能为空");

        Condition.AddCondition($"{key} LIKE {{}}", $"%{suffix}");
        return this;
    }

    /// <summary>
    /// 添加包含子串条件（key LIKE '%substring%'）
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="subString">子字符串（不能为空）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/子串为空时抛出</exception>
    public MySqlQuery<T> WhereContains(string key, string subString)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (subString == null) throw new ArgumentNullException(nameof(subString), "子字符串不能为空");

        Condition.AddCondition($"{key} LIKE {{}}", $"%{subString}%");
        return this;
    }

    /// <summary>
    /// 添加正则匹配条件（key REGEXP 'regex'）
    /// 注意：使用 MySQL 原生正则语法，非 .NET 正则
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <param name="regex">正则表达式（MySQL 语法，不能为空）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名/正则为空时抛出</exception>
    public MySqlQuery<T> WhereMatches(string key, string regex)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "筛选字段名不能为空");
        if (regex == null) throw new ArgumentNullException(nameof(regex), "正则表达式不能为空");

        Condition.AddCondition($"{key} REGEXP {{}}", regex);
        return this;
    }
    #endregion

    #region 排序/分页/字段选择
    /// <summary>
    /// 添加升序排序
    /// </summary>
    /// <param name="key">排序字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> OrderByAscending(string key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "排序字段名不能为空");
        Condition.AddOrderBy(key, true);
        return this;
    }

    /// <summary>
    /// 添加降序排序
    /// </summary>
    /// <param name="key">排序字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> OrderByDescending(string key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "排序字段名不能为空");
        Condition.AddOrderBy(key, false);
        return this;
    }

    /// <summary>
    /// 追加升序排序（同 OrderByAscending，语义别名）
    /// </summary>
    /// <param name="key">排序字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> AddAscendingOrder(string key)
    {
        return OrderByAscending(key);
    }

    /// <summary>
    /// 追加降序排序（同 OrderByDescending，语义别名）
    /// </summary>
    /// <param name="key">排序字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> AddDescendingOrder(string key)
    {
        return OrderByDescending(key);
    }

    /// <summary>
    /// 指定要查询的字段（SELECT 子句）
    /// 多次调用会追加字段，自动去重
    /// </summary>
    /// <param name="key">字段名（支持 [Column] 特性映射）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentNullException">字段名为空时抛出</exception>
    public MySqlQuery<T> Select(string key)
    {
        if (string.IsNullOrEmpty(key)) throw new ArgumentNullException(nameof(key), "查询字段名不能为空");
        Condition.AddSelectField(key);
        return this;
    }

    /// <summary>
    /// 设置分页跳过的记录数
    /// </summary>
    /// <param name="value">跳过数（非负，负数自动转为0）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    /// <exception cref="ArgumentOutOfRangeException">跳过数为负数时抛出（可选，此处容错转为0）</exception>
    public MySqlQuery<T> Skip(int value)
    {
        Condition.Skip = value >= 0 ? value : 0;
        return this;
    }

    /// <summary>
    /// 设置分页返回的最大记录数
    /// </summary>
    /// <param name="value">最大记录数（非负，负数自动转为0）</param>
    /// <returns>当前查询实例（链式调用）</returns>
    public MySqlQuery<T> Limit(int value)
    {
        Condition.Limit = value >= 0 ? value : 0;
        return this;
    }
    #endregion

    #region 执行查询方法（核心逻辑：字段映射 + 类型转换）
    /// <summary>
    /// 获取匹配条件的记录总数
    /// </summary>
    /// <returns>符合条件的记录总数</returns>
    /// <exception cref="MySqlException">数据库连接/执行失败时抛出</exception>
    public async Task<int> Count()
    {
        using var connection = new MySqlConnection(SQLService.ConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);

        var sqlBuilder = new StringBuilder();
        sqlBuilder.AppendLine($"SELECT COUNT(*) FROM {TableName}");
        sqlBuilder.AppendLine(Condition.BuildWhereClause());

        using var command = new MySqlCommand(sqlBuilder.ToString().Trim(), connection);
        AddParametersToCommand(command);

        return Convert.ToInt32(await command.ExecuteScalarAsync().ConfigureAwait(false));
    }

    /// <summary>
    /// 根据 ID 获取单条记录
    /// </summary>
    /// <param name="id">记录 ID（字符串格式，自动转换为数字）</param>
    /// <returns>匹配的实体实例（无匹配返回 null）</returns>
    /// <exception cref="ArgumentNullException">ID 为空时抛出</exception>
    public async Task<T> Get(string id)
    {
        if (string.IsNullOrEmpty(id))
            throw new ArgumentNullException(nameof(id), "查询ID不能为空");

        return await WhereEqualTo("id", id).Limit(1).First().ConfigureAwait(false);
    }

    /// <summary>
    /// 重载：根据数字类型 ID 获取单条记录
    /// </summary>
    /// <param name="id">记录 ID（数字类型）</param>
    /// <returns>匹配的实体实例（无匹配返回 null）</returns>
    /// <exception cref="ArgumentOutOfRangeException">ID 小于等于0时抛出</exception>
    public async Task<T> Get(long id)
    {
        if (id <= 0)
            throw new ArgumentOutOfRangeException(nameof(id), "查询ID必须大于0");

        return await WhereEqualTo("id", id).Limit(1).First().ConfigureAwait(false);
    }

    /// <summary>
    /// 执行查询，返回所有匹配的记录
    /// 核心优化：
    /// 1. 支持 [Column] 特性的字段名映射
    /// 2. 健壮的类型转换（int→long、string→DateTime、可空类型等）
    /// 3. 单个字段映射失败不影响整体，仅打印日志
    /// 4. 自动处理 DBNull → null/默认值
    /// </summary>
    /// <returns>实体列表（无匹配返回空列表）</returns>
    /// <exception cref="MySqlException">数据库连接/执行失败时抛出</exception>
    public async Task<List<T>> Find()
    {
        using var connection = new MySqlConnection(SQLService.ConnectionString);
        await connection.OpenAsync().ConfigureAwait(false);

        var sqlBuilder = new StringBuilder();
        // 容错：默认查询所有字段（*），避免 SelectClause 为空
        var selectClause = string.IsNullOrEmpty(Condition.BuildSelectClause()) ? "*" : Condition.BuildSelectClause();
        sqlBuilder.AppendLine($"SELECT {selectClause} FROM {TableName}");
        sqlBuilder.AppendLine(Condition.BuildWhereClause());
        sqlBuilder.AppendLine(Condition.BuildOrderByClause());
        sqlBuilder.AppendLine(Condition.BuildLimitClause());

        using var command = new MySqlCommand(sqlBuilder.ToString().Trim(), connection);
        AddParametersToCommand(command);

        using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);
        var result = new List<T>();
        var properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            var entity = new T();
            foreach (var prop in properties)
            {
                if (!prop.CanWrite) continue; // 跳过不可写属性

                try
                {
                    // 步骤1：获取数据库字段名（优先 [Column] 特性，无则用属性名）
                    string dbFieldName = GetDatabaseFieldName(prop);

                    // 步骤2：检查字段是否存在于查询结果中
                    int ordinal;
                    try
                    {
                        ordinal = reader.GetOrdinal(dbFieldName);
                    }
                    catch (IndexOutOfRangeException)
                    {
                        // 字段不存在时跳过（实体有但数据库无该字段）
                        continue;
                    }

                    // 步骤3：处理 DBNull（空值）
                    if (reader.IsDBNull(ordinal))
                    {
                        // 可空类型赋值 null，值类型保留默认值
                        if (prop.PropertyType.IsNullableType())
                        {
                            prop.SetValue(entity, null);
                        }
                        continue;
                    }

                    // 步骤4：健壮的类型转换（适配各种数据类型）
                    var dbValue = reader.GetValue(ordinal);
                    var targetValue = ConvertValueToTargetType(dbValue, prop.PropertyType);
                    prop.SetValue(entity, targetValue);
                }
                catch (Exception ex)
                {
                    // 单个字段映射失败不影响整体，打印日志后跳过
                    Console.WriteLine($"【警告】字段映射失败 - 实体属性：{prop.Name}，原因：{ex.Message}");
                    continue;
                }
            }
            result.Add(entity);
        }

        return result;
    }

    /// <summary>
    /// 获取第一条匹配的记录
    /// </summary>
    /// <returns>第一条匹配的实体（无匹配返回 null）</returns>
    public async Task<T> First()
    {
        var list = await Limit(1).Find().ConfigureAwait(false);
        return list.FirstOrDefault();
    }
    #endregion

    #region 组合查询（AND/OR）
    /// <summary>
    /// 组合多个查询（AND 条件）
    /// 所有子查询的条件会用 AND 连接，且必须针对同一张表
    /// </summary>
    /// <param name="queries">查询列表（不能为空）</param>
    /// <returns>组合后的查询实例</returns>
    /// <exception cref="ArgumentNullException">查询列表为空时抛出</exception>
    /// <exception cref="InvalidOperationException">子查询表名不一致时抛出</exception>
    public static MySqlQuery<T> And(IEnumerable<MySqlQuery<T>> queries)
    {
        return CombineQueries(queries, "AND");
    }

    /// <summary>
    /// 组合多个查询（OR 条件）
    /// 所有子查询的条件会用 OR 连接，且必须针对同一张表
    /// </summary>
    /// <param name="queries">查询列表（不能为空）</param>
    /// <returns>组合后的查询实例</returns>
    /// <exception cref="ArgumentNullException">查询列表为空时抛出</exception>
    /// <exception cref="InvalidOperationException">子查询表名不一致时抛出</exception>
    public static MySqlQuery<T> Or(IEnumerable<MySqlQuery<T>> queries)
    {
        return CombineQueries(queries, "OR");
    }

    /// <summary>
    /// 组合查询的核心实现
    /// </summary>
    /// <param name="queries">查询列表</param>
    /// <param name="combineType">组合类型（AND/OR）</param>
    /// <returns>组合后的查询实例</returns>
    /// <exception cref="ArgumentNullException">查询列表为空时抛出</exception>
    /// <exception cref="InvalidOperationException">子查询表名不一致时抛出</exception>
    private static MySqlQuery<T> CombineQueries(IEnumerable<MySqlQuery<T>> queries, string combineType)
    {
        if (queries == null || !queries.Any())
            throw new ArgumentNullException(nameof(queries), "组合查询的子查询列表不能为空");

        var queryList = queries.ToList();
        var tableName = queryList.First().TableName;

        // 校验：所有子查询必须针对同一张表
        if (queryList.Any(q => q.TableName != tableName))
            throw new InvalidOperationException("所有组合查询的子查询必须针对同一张表");

        // 创建组合后的查询实例（复用第一个子查询的连接字符串）
        var combinedQuery = new MySqlQuery<T>(tableName );
        var combinedConditions = new List<string>();

        // 合并 WHERE 条件（每个子查询的条件用括号包裹，避免优先级问题）
        foreach (var query in queryList)
        {
            var whereClause = query.Condition.BuildWhereClause();
            if (!string.IsNullOrEmpty(whereClause))
            {
                // 移除 WHERE 关键字，仅保留条件部分
                var conditionPart = whereClause.Replace("WHERE ", "").Trim();
                combinedConditions.Add($"({conditionPart})");
            }
        }

        // 添加组合后的条件
        if (combinedConditions.Count > 0)
        {
            var combinedCondition = string.Join($" {combineType} ", combinedConditions);
            combinedQuery.Condition.AddCondition(combinedCondition, DBNull.Value);
        }

        // 合并所有子查询的参数
        foreach (var query in queryList)
        {
            foreach (var param in query.Condition.GetParameters())
            {
                // 重新生成参数名，避免冲突
                var newParamName = $"@comb_{combinedQuery.Condition.GetParameters().Count}";
                combinedQuery.Condition.AddCondition(newParamName + " = " + newParamName, param.Value);
            }
        }

        // 合并排序、分页、字段选择（仅保留第一个子查询的配置，如需自定义可扩展）
        combinedQuery.Condition.OrderBy.AddRange(queryList.First().Condition.OrderBy);
        combinedQuery.Condition.SelectFields.AddRange(queryList.First().Condition.SelectFields);
        combinedQuery.Condition.Skip = queryList.First().Condition.Skip;
        combinedQuery.Condition.Limit = queryList.First().Condition.Limit;

        return combinedQuery;
    }
    #endregion

    #region 私有辅助方法
    /// <summary>
    /// 将参数添加到 MySQL 命令对象
    /// </summary>
    /// <param name="command">MySQL 命令实例</param>
    private void AddParametersToCommand(MySqlCommand command)
    {
        foreach (var param in Condition.GetParameters())
        {
            // 空值处理：null → DBNull.Value
            var paramValue = param.Value ?? DBNull.Value;
            command.Parameters.AddWithValue(param.Key, paramValue);
        }
    }

    /// <summary>
    /// 获取实体属性对应的数据库字段名（适配 [Column] 特性）
    /// 匹配规则：
    /// 1. 优先取 [Column(Name="xxx")] 特性指定的名称
    /// 2. 无特性则按约定映射（OpenId → _openid、CreatedAt → createdAt 等）
    /// 3. 兜底使用属性名（小写）
    /// </summary>
    /// <param name="prop">实体属性信息</param>
    /// <returns>数据库字段名</returns>
    private string GetDatabaseFieldName(PropertyInfo prop)
    {
        // 读取 [Column] 特性
        var columnAttr = prop.GetCustomAttribute<ColumnAttribute>();
        if (columnAttr != null && !string.IsNullOrEmpty(columnAttr.Name))
        {
            return columnAttr.Name;
        }

        // 按业务约定映射常见字段
        var propNameLower = prop.Name.ToLower();
        return propNameLower switch
        {
            "openid" => "_openid",
            "createdat" => "createdAt",
            "updatedat" => "updatedAt",
            "id" => "id",
            _ => prop.Name // 兜底使用属性名
        };
    }

    /// <summary>
    /// 健壮的类型转换（适配数据库返回值 → 实体属性类型）
    /// 支持场景：
    /// 1. DBNull → null/值类型默认值
    /// 2. int → long（数据库 int 主键 → 实体 long 字段）
    /// 3. string → DateTime（字符串日期 → DateTime 类型）
    /// 4. 可空类型（Nullable<T>）的自动适配
    /// </summary>
    /// <param name="value">数据库读取的原始值</param>
    /// <param name="targetType">实体属性的目标类型</param>
    /// <returns>转换后的值（转换失败返回类型默认值）</returns>
    private object ConvertValueToTargetType(object value, Type targetType)
    {
        // 处理空值
        if (value == null || value is DBNull)
        {
            return targetType.IsNullableType() ? null : Activator.CreateInstance(targetType);
        }

        // 解析可空类型的底层类型（如 int? → int）
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        try
        {
            // 特殊转换：int → long
            if (underlyingType == typeof(long) && value is int)
            {
                return Convert.ToInt64(value);
            }
            // 特殊转换：string → DateTime
            else if (underlyingType == typeof(DateTime) && value is string strVal)
            {
                return DateTime.TryParse(strVal, out var dt) ? dt : DateTime.MinValue;
            }
            // 特殊转换：string → DateTime?
            else if (targetType == typeof(DateTime?) && value is string strVal2)
            {
                return DateTime.TryParse(strVal2, out var dt2) ? (DateTime?)dt2 : null;
            }
            // 通用类型转换
            else
            {
                return Convert.ChangeType(value, underlyingType);
            }
        }
        catch
        {
            // 转换失败：值类型返回默认值，引用类型返回 null
            return underlyingType.IsValueType ? Activator.CreateInstance(underlyingType) : null;
        }
    }
    #endregion
}



