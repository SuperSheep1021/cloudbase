using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

#region 新增：类型扩展方法（和 MySqlQuery<T> 对齐）
/// <summary>
/// 类型扩展方法类，提供可空类型判断能力
/// </summary>
public static class TypeExtensions
{
    /// <summary>
    /// 判断指定类型是否为可空类型
    /// </summary>
    /// <param name="type">待判断的类型</param>
    /// <returns>true=可空类型，false=非可空值类型</returns>
    public static bool IsNullableType(this Type type)
    {
        // 值类型且非Nullable泛型则为不可空；引用类型/Nullable泛型为可空
        return !type.IsValueType || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>));
    }
}
#endregion

/// <summary>
/// MySQL 数据对象基类，封装数据库表记录的核心操作（新增/更新/删除/查询）
/// 设计思路：对齐 LeanCloud LCObject 接口，适配 MySQL 存储特性
/// </summary>
public class MySQLObject
{
    // 常量定义
    private static readonly Dictionary<string, MySQLSubclassInfo> _subclassNameDict = new Dictionary<string, MySQLSubclassInfo>();

    // 核心修复：id 改为 string 类型（已调整）
    private string _openid = string.Empty;
    private string _id; // 已是string，保留
    private DateTime _createdAt;

    // 修正 Data 类型（确保 Id 是 string）
    internal MySQLObjectData Data { get; private set; }

    internal Dictionary<string, object> EstimatedData { get; private set; }
    internal Dictionary<string, IMySQLOperation> OperationDict { get; private set; }

    public string ClassName => Data.TableName;

    // 1. 修复 Id 属性（适配 string 类型，移除数值型逻辑）
    [Column("id")] // 映射数据库的 varchar 类型 id 字段
    public virtual string Id
    {
        get
        {
            // 优先取本地缓存，兜底从Data中取（兼容旧数据）
            if (!string.IsNullOrEmpty(_id))
                return _id;

            // 原代码中是 Data.CustomProperties["_id"]，改为 Data.Id（核心！）
            if (!string.IsNullOrEmpty(Data.Id))
                return Data.Id;

            return string.Empty;
        }
        set
        {
            _id = value ?? GenerateSnowflakeVarcharId(); // 空值时自动生成字符串ID
            IsDirty = true;

            // 同步到操作字典，确保插入时包含 id 字段
            ApplyOperation("id", new MySQLSetOperation(_id));
        }
    }

    // CreatedAt/OpenId 属性保持不变
    [Column("createdAt")]
    public virtual DateTime CreatedAt
    {
        get => _createdAt != DateTime.MinValue ? _createdAt : Data.CreatedAt;
        set => _createdAt = value;
    }

    [Column("_openid")]
    public virtual string OpenId
    {
        get
        {
            if (!string.IsNullOrEmpty(_openid))
                return _openid;

            if (Data.CustomProperties.TryGetValue("_openid", out var val) && val != null)
                return val.ToString();

            return string.Empty;
        }
        set
        {
            _openid = value ?? string.Empty;
            IsDirty = true;
            ApplyOperation("_openid", new MySQLSetOperation(_openid));
        }
    }

    protected bool IsDirty { get; set; }

    // 索引器保持不变
    public object this[string key]
    {
        get
        {
            if (EstimatedData.TryGetValue(key, out var value))
                return value;
            return null;
        }
        set
        {
            if (string.IsNullOrEmpty(key))
                throw new ArgumentNullException(nameof(key));

            if (new[] { "id", "createdAt", "tableName" }.Contains(key))
                throw new ArgumentException($"{key} is reserved by MySQLObject");

            var op = new MySQLSetOperation(value);
            ApplyOperation(key, op);
        }
    }

    // 2. 修复构造函数：初始化时自动生成字符串 ID
    public MySQLObject(string tableName)
    {
        if (string.IsNullOrEmpty(tableName))
            throw new ArgumentNullException(nameof(tableName));

        Data = new MySQLObjectData { TableName = tableName };
        EstimatedData = new Dictionary<string, object>();
        OperationDict = new Dictionary<string, IMySQLOperation>();
        IsDirty = true;

        // 初始化：自动生成字符串 ID（核心！替代数据库自增）
        _id = GenerateSnowflakeVarcharId();
        _openid = string.Empty;
        _createdAt = DateTime.MinValue;

        // 强制将 id 加入操作字典，确保插入时包含
        ApplyOperation("id", new MySQLSetOperation(_id));
    }

    // ApplyOperation/Unset/Increment 方法保持不变
    private void ApplyOperation(string key, IMySQLOperation op)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentNullException(nameof(key), "字段名不能为空");

        if (op is MySQLDeleteOperation)
        {
            EstimatedData.Remove(key);
        }
        else
        {
            object currentValue = EstimatedData.TryGetValue(key, out var val) ? val : null;
            EstimatedData[key] = op.Apply(currentValue, key);
        }

        OperationDict[key] = op;
        IsDirty = true;
    }

    public void Unset(string key)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentNullException(nameof(key));
        ApplyOperation(key, new MySQLDeleteOperation());
    }

    public void Increment(string key, object value)
    {
        if (string.IsNullOrEmpty(key))
            throw new ArgumentNullException(nameof(key));
        if (value == null)
            throw new ArgumentNullException(nameof(value));
        ApplyOperation(key, new MySQLIncrementOperation(value));
    }

    // Save 方法保持不变（内部调用 InsertAsync/UpdateAsync 会修复）
    public async Task<MySQLObject> Save(bool fetchWhenSave = false)
    {
        if (!IsDirty)
            return this;

        using var connection = new MySqlConnection(SQLService.ConnectionString);
        try
        {
            await connection.OpenAsync();

            bool tableExists = await CheckTableExistsAsync(connection, Data.TableName);
            if (!tableExists)
            {
                await CreateTableIfNotExistsAsync(connection, Data.TableName);
                Console.WriteLine($"自动创建数据表：{Data.TableName}");
            }

            // 3. 修复新增判断条件：从 string.IsNullOrEmpty(Data.Id) 判断（原是 Data.Id == 0）
            if (string.IsNullOrEmpty(Data.Id))
            {
                await InsertAsync(connection);
            }
            else
            {
                await UpdateAsync(connection);
            }

            if (fetchWhenSave)
                await FetchAsync(connection);

            OperationDict.Clear();
            IsDirty = false;
            return this;
        }
        catch (MySqlException ex)
        {
            string errorMsg = ex.Number switch
            {
                1146 => $"执行数据库操作失败：表 '{Data.TableName}' 不存在（错误码：{ex.Number}）",
                1045 => $"数据库连接失败：用户名或密码错误（错误码：{ex.Number}）",
                1049 => $"数据库不存在（错误码：{ex.Number}）",
                1054 => $"执行数据库操作失败：表 '{Data.TableName}' 中不存在字段 '{ex.Message.Split('\'')[1]}'（错误码：{ex.Number}）",
                _ => $"MySQL 操作异常（错误码：{ex.Number}）：{ex.Message}"
            };

            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {errorMsg}");
            throw new InvalidOperationException(errorMsg, ex);
        }
        catch (Exception ex)
        {
            string errorMsg = $"保存数据时发生未知错误：{ex.Message}";
            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {errorMsg}");
            throw new InvalidOperationException(errorMsg, ex);
        }
    }

    // Delete 方法：修复 Data.Id 判断（从数值型改为 string）
    public async Task Delete()
    {
        // 原是 Data.Id == 0，改为 string.IsNullOrEmpty
        if (string.IsNullOrEmpty(Data.Id))
            throw new InvalidOperationException("Cannot delete an unsaved object");

        using var connection = new MySqlConnection(SQLService.ConnectionString);
        try
        {
            await connection.OpenAsync();

            bool tableExists = await CheckTableExistsAsync(connection, Data.TableName);
            if (!tableExists)
            {
                throw new InvalidOperationException($"表 '{Data.TableName}' 不存在，无法执行删除操作");
            }

            var sql = $"DELETE FROM `{Data.TableName}` WHERE id = @id";
            using var cmd = new MySqlCommand(sql, connection);
            cmd.Parameters.AddWithValue("@id", Data.Id);
            await cmd.ExecuteNonQueryAsync();

            Data.Id = string.Empty;
            IsDirty = false;
        }
        catch (MySqlException ex)
        {
            string errorMsg = $"删除数据失败（错误码：{ex.Number}）：{ex.Message}";
            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {errorMsg}");
            throw new InvalidOperationException(errorMsg, ex);
        }
    }

    // CreateWithoutData 方法：修复 ID 类型为 string
    public static MySQLObject CreateWithoutData(string tableName, string id)
    {
        if (string.IsNullOrEmpty(tableName))
            throw new ArgumentNullException(nameof(tableName));
        if (string.IsNullOrEmpty(id))
            throw new ArgumentOutOfRangeException(nameof(id));

        var obj = new MySQLObject(tableName);
        obj.Data.Id = id; // 直接赋值 string 类型 ID
        obj.IsDirty = false;
        return obj;
    }

    // Create/SaveAll/DeleteAll/RegisterSubclass 方法保持不变
    public static MySQLObject Create(string tableName)
    {
        if (string.IsNullOrEmpty(tableName))
            throw new ArgumentNullException(nameof(tableName));

        if (_subclassNameDict.TryGetValue(tableName, out var info))
            return info.Constructor();
        return new MySQLObject(tableName);
    }

    public static async Task<List<MySQLObject>> SaveAll(IEnumerable<MySQLObject> objects)
    {
        if (objects == null)
            throw new ArgumentNullException(nameof(objects));

        var list = objects.ToList();
        foreach (var obj in list)
        {
            if (obj.IsDirty)
                await obj.Save();
        }
        return list;
    }

    public async Task DeleteAll(IEnumerable<MySQLObject> objects)
    {
        if (objects == null)
            throw new ArgumentNullException(nameof(objects));

        // 修复：判断 string.IsNullOrEmpty(o.Data.Id)
        var list = objects.Where(o => !string.IsNullOrEmpty(o.Data.Id)).ToList();
        if (list.Count == 0)
            return;

        var tableName = list.First().Data.TableName;
        if (list.Any(o => o.Data.TableName != tableName))
            throw new InvalidOperationException("All objects must belong to the same table");

        using var connection = new MySqlConnection(SQLService.ConnectionString);
        try
        {
            await connection.OpenAsync();

            bool tableExists = await CheckTableExistsAsync(connection, tableName);
            if (!tableExists)
            {
                throw new InvalidOperationException($"表 '{tableName}' 不存在，无法执行批量删除操作");
            }

            var ids = list.Select(o => o.Data.Id).ToList();
            // 修复：字符串 ID 需要加单引号
            var sql = $"DELETE FROM `{tableName}` WHERE id IN ('{string.Join("','", ids)}')";

            using var cmd = new MySqlCommand(sql, connection);
            await cmd.ExecuteNonQueryAsync();

            foreach (var obj in list)
            {
                obj.Data.Id = string.Empty;
                obj.IsDirty = false;
            }
        }
        catch (MySqlException ex)
        {
            string errorMsg = $"批量删除数据失败（错误码：{ex.Number}）：{ex.Message}";
            Console.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {errorMsg}");
            throw new InvalidOperationException(errorMsg, ex);
        }
    }

    public static void RegisterSubclass<T>(string tableName, Func<T> constructor, string endpoint = null) where T : MySQLObject
    {
        if (string.IsNullOrEmpty(tableName))
            throw new ArgumentNullException(nameof(tableName));
        if (constructor == null)
            throw new ArgumentNullException(nameof(constructor));

        _subclassNameDict[tableName] = new MySQLSubclassInfo(tableName, constructor, endpoint);
    }

    // 4. 修复 InsertAsync 方法：移除数值型 ID 逻辑，主动插入字符串 ID
    private async Task InsertAsync(MySqlConnection conn)
    {
        var fieldValues = new Dictionary<string, object>();

        Console.WriteLine($"待插入的字段列表（OperationDict）：{string.Join(",", OperationDict.Keys)}");

        foreach (var kvp in OperationDict)
        {
            var key = kvp.Key;
            var op = kvp.Value;

            MySQLSetOperation setOp = op as MySQLSetOperation;
            if (setOp == null)
            {
                Console.WriteLine($"跳过非 Set 操作：{key}，操作类型：{op.GetType().Name}");
                continue;
            }

            var fieldValue = setOp.Apply(null, key);
            fieldValues[key] = fieldValue;

            Console.WriteLine($"加入插入字段：{key}，值：{fieldValue ?? "DBNull"}");
        }

        // 强制加入 id 和 _openid（确保必存在）
        var idValue = this.Id; // 读取字符串 ID
        var openIdValue = this.OpenId;
        fieldValues["id"] = idValue; // 核心！主动加入 string 类型 id
        fieldValues["_openid"] = openIdValue;
        Console.WriteLine($"强制加入字段：id={idValue}，_openid={openIdValue}");

        await CheckAndAddMissingColumnsAsync(conn, Data.TableName, fieldValues);

        var fields = new List<string> { "createdAt" };
        var values = new List<string> { "@createdAt" };
        var cmd = new MySqlCommand { Connection = conn };

        foreach (var kvp in fieldValues)
        {
            var key = kvp.Key;
            var fieldValue = kvp.Value;

            fields.Add(key);
            var paramName = $"@{key}";
            values.Add(paramName);
            cmd.Parameters.AddWithValue(paramName, fieldValue ?? DBNull.Value);
        }

        var now = DateTime.Now;
        cmd.Parameters.AddWithValue("@createdAt", now);

        var sql = $"INSERT INTO `{Data.TableName}` ({string.Join(",", fields)}) VALUES ({string.Join(",", values)})";
        Console.WriteLine($"最终执行的 INSERT SQL：{sql}");
        cmd.CommandText = sql;

        // 执行插入
        await cmd.ExecuteNonQueryAsync();

        // 5. 修复：更新 Data.Id 为字符串类型（移除 cmd.LastInsertedId）
        Data.Id = idValue; // 直接使用生成的字符串 ID，而非数据库自增
        Data.CreatedAt = now;

        MergeData(EstimatedData);
    }

    // UpdateAsync 方法保持不变
    private async Task UpdateAsync(MySqlConnection conn)
    {
        var setClauses = new List<string>();
        var cmd = new MySqlCommand { Connection = conn };

        foreach (var kvp in OperationDict)
        {
            var key = kvp.Key;
            var op = kvp.Value;
            setClauses.Add(op.ToSqlFragment(key));

            if (op is MySQLSetOperation setOp)
                cmd.Parameters.AddWithValue($"@{key}", setOp.Apply(null, key) ?? DBNull.Value);
        }

        if (setClauses.Count == 0)
        {
            Console.WriteLine("无需要更新的字段，跳过UPDATE操作");
            return;
        }

        // 修复：参数为 string 类型 ID
        cmd.Parameters.AddWithValue("@id", Data.Id);

        var sql = $"UPDATE `{Data.TableName}` SET {string.Join(",", setClauses)} WHERE id = @id";
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();

        MergeData(EstimatedData);
    }

    // 6. 修复 FetchAsync 方法：解析 string 类型 ID
    private async Task FetchAsync(MySqlConnection conn, IEnumerable<string> keys = null)
    {
        // 修复：判断 string.IsNullOrEmpty(Data.Id)
        if (string.IsNullOrEmpty(Data.Id))
            throw new InvalidOperationException("Cannot fetch an unsaved object");

        string fields;
        if (keys == null)
        {
            fields = "*";
        }
        else
        {
            var keyList = keys.ToList();
            var systemFields = new List<string> { "id", "createdAt" };
            var allFields = keyList.Concat(systemFields.Where(f => !keyList.Contains(f))).Distinct();
            fields = string.Join(",", allFields);
        }

        var sql = $"SELECT {fields} FROM `{Data.TableName}` WHERE id = @id";

        using (var cmd = new MySqlCommand(sql, conn))
        {
            // 修复：参数为 string 类型 ID
            cmd.Parameters.AddWithValue("@id", Data.Id);

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    // 修复：解析 string 类型 ID（移除 ConvertToLong）
                    int idOrdinal = reader.GetOrdinal("id");
                    Data.Id = reader.IsDBNull(idOrdinal) ? string.Empty : reader.GetString(idOrdinal);

                    // 解析创建时间
                    int createdAtOrdinal = reader.GetOrdinal("createdAt");
                    Data.CreatedAt = reader.IsDBNull(createdAtOrdinal)
                        ? DateTime.MinValue
                        : ConvertToDateTime(reader.GetValue(createdAtOrdinal));

                    // 解析自定义字段
                    var customProps = new Dictionary<string, object>();
                    var entityType = this.GetType();
                    var properties = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance);

                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        var dbFieldName = reader.GetName(i);
                        if (dbFieldName.Equals("id", StringComparison.OrdinalIgnoreCase) ||
                            dbFieldName.Equals("createdAt", StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var prop = properties.FirstOrDefault(p =>
                        {
                            var columnAttr = p.GetCustomAttribute<ColumnAttribute>();
                            return (columnAttr != null && columnAttr.Name == dbFieldName) || p.Name == dbFieldName;
                        });

                        if (prop == null)
                        {
                            customProps[dbFieldName] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                            continue;
                        }

                        object value = reader.IsDBNull(i) ? null : ConvertValueToTargetType(reader.GetValue(i), prop.PropertyType);
                        customProps[prop.Name] = value;
                    }

                    MergeData(customProps);
                }
            }
        }
    }

    // MergeData/ToString 方法保持不变
    private void MergeData(Dictionary<string, object> newData)
    {
        if (newData == null) return;

        foreach (var kvp in newData)
        {
            if (!Data.CustomProperties.ContainsKey(kvp.Key))
                Data.CustomProperties.Add(kvp.Key, kvp.Value);
            else
                Data.CustomProperties[kvp.Key] = kvp.Value;
        }

        EstimatedData = new Dictionary<string, object>(Data.CustomProperties);
    }

    public override string ToString()
    {
        var data = new
        {
            id = Data.Id,
            tableName = Data.TableName,
            createdAt = Data.CreatedAt,
            properties = EstimatedData
        };
        return JsonConvert.SerializeObject(data, Formatting.Indented);
    }

    #region 字段检查和自动添加方法（保持不变）
    private async Task<bool> CheckColumnExistsAsync(MySqlConnection connection, string tableName, string columnName)
    {
        string checkSql = @"
        SELECT COUNT(*) 
        FROM information_schema.columns 
        WHERE table_schema = DATABASE() 
        AND table_name = @TableName 
        AND column_name = @ColumnName";

        using var cmd = new MySqlCommand(checkSql, connection);
        cmd.Parameters.AddWithValue("@TableName", tableName);
        cmd.Parameters.AddWithValue("@ColumnName", columnName);

        int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    private string GetMySqlColumnType(object value)
    {
        if (value == null) return "VARCHAR(255)";

        return value.GetType() switch
        {
            Type t when t == typeof(string) => "VARCHAR(255)",
            Type t when t == typeof(int) || t == typeof(long) => "BIGINT",
            Type t when t == typeof(decimal) || t == typeof(double) => "DECIMAL(18,2)",
            Type t when t == typeof(bool) => "TINYINT(1)",
            Type t when t == typeof(DateTime) => "DATETIME",
            _ => "VARCHAR(255)"
        };
    }

    private async Task AddColumnIfNotExistsAsync(MySqlConnection connection, string tableName, string columnName, object value)
    {
        bool columnExists = await CheckColumnExistsAsync(connection, tableName, columnName);
        if (columnExists) return;

        string columnType = GetMySqlColumnType(value);
        string alterSql = $"ALTER TABLE `{tableName}` ADD COLUMN `{columnName}` {columnType} NULL";

        using var cmd = new MySqlCommand(alterSql, connection);
        await cmd.ExecuteNonQueryAsync();
        Console.WriteLine($"自动为表 {tableName} 添加字段：{columnName}，类型：{columnType}");
    }

    private async Task CheckAndAddMissingColumnsAsync(MySqlConnection connection, string tableName, Dictionary<string, object> fieldValues)
    {
        foreach (var kvp in fieldValues)
        {
            if (kvp.Key.Equals("createdAt", StringComparison.OrdinalIgnoreCase))
                continue;

            await AddColumnIfNotExistsAsync(connection, tableName, kvp.Key, kvp.Value);
        }
    }
    #endregion

    #region 表存在性检查和创建方法（修复：id 字段改为 VARCHAR）
    private async Task<bool> CheckTableExistsAsync(MySqlConnection connection, string tableName)
    {
        string checkSql = @"
            SELECT COUNT(*) 
            FROM information_schema.tables 
            WHERE table_schema = DATABASE() 
            AND table_name = @TableName";

        using var cmd = new MySqlCommand(checkSql, connection);
        cmd.Parameters.AddWithValue("@TableName", tableName);

        int count = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        return count > 0;
    }

    // 7. 修复自动建表 SQL：id 改为 VARCHAR 并添加唯一索引
    private async Task CreateTableIfNotExistsAsync(MySqlConnection connection, string tableName)
    {
        string createSql = $@"
        CREATE TABLE IF NOT EXISTS `{tableName}` (
            `id` VARCHAR(64) NOT NULL COMMENT '主键ID（字符串）',
            `createdAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
            `name` VARCHAR(255) NULL,
            `_openid` VARCHAR(255) NOT NULL DEFAULT '',
            PRIMARY KEY (`id`), -- 主键
            UNIQUE INDEX idx_unique_id (`id`) -- 唯一索引确保不重复
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;";

        using var cmd = new MySqlCommand(createSql, connection);
        await cmd.ExecuteNonQueryAsync();
    }
    #endregion

    #region 类型转换辅助方法（移除 ConvertToLong，保留其他）
    // 移除 ConvertToLong 方法（不再需要）

    private DateTime ConvertToDateTime(object value)
    {
        if (value == null || value is DBNull) return DateTime.MinValue;
        if (value is DateTime dt) return dt;
        if (DateTime.TryParse(value.ToString(), out var result)) return result;
        return DateTime.MinValue;
    }

    private object ConvertValueToTargetType(object value, Type targetType)
    {
        if (value == null || value is DBNull)
        {
            return targetType.IsNullableType() ? null : Activator.CreateInstance(targetType);
        }

        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        try
        {
            if (underlyingType == typeof(DateTime))
            {
                if (value is string strVal)
                {
                    return DateTime.TryParse(strVal, out var dt) ? dt : DateTime.MinValue;
                }
                else
                {
                    return Convert.ChangeType(value, underlyingType);
                }
            }
            else if (targetType == typeof(DateTime?))
            {
                if (value is string strVal)
                {
                    return DateTime.TryParse(strVal, out var dt) ? dt : (DateTime?)null;
                }
                else if (value is DateTime dtVal)
                {
                    return (DateTime?)dtVal;
                }
                else
                {
                    return null;
                }
            }
            else
            {
                return Convert.ChangeType(value, underlyingType);
            }
        }
        catch
        {
            return underlyingType.IsValueType ? Activator.CreateInstance(underlyingType) : null;
        }
    }
    #endregion

    // 雪花算法生成字符串 ID（保持不变）
    private string GenerateSnowflakeVarcharId()
    {
        long timestamp = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
        long workerId = 1;
        long sequence = new Random().Next(0, 999);

        long snowflakeId = (timestamp << 22) | (workerId << 12) | sequence;
        return snowflakeId.ToString();
    }
}



