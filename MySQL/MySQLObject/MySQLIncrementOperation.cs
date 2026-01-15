// 自增操作（对应 LCNumberOperation）- .NET Core 3.1 兼容版
using System;

/// <summary>
/// 字段自增操作类，实现IMySQLOperation接口
/// 支持数字类型字段的增量更新（如：count = count + 1）
/// </summary>
public class MySQLIncrementOperation : IMySQLOperation
{
    /// <summary>
    /// 自增数值
    /// </summary>
    private object _value;

    /// <summary>
    /// 构造函数，初始化自增数值
    /// </summary>
    /// <param name="value">自增数值（仅支持整数类型）</param>
    public MySQLIncrementOperation(object value) => _value = value;

    /// <summary>
    /// 应用自增操作到当前值
    /// </summary>
    /// <param name="currentValue">字段当前值</param>
    /// <param name="key">字段名（未使用）</param>
    /// <returns>自增后的值</returns>
    public object Apply(object currentValue, string key)
    {
        if (currentValue == null)
            currentValue = 0;

        if (currentValue is int intVal && _value is int incrementInt)
            return intVal + incrementInt;
        else if (currentValue is long longVal && _value is long incrementLong)
            return longVal + incrementLong;
        else
            return Convert.ToDecimal(currentValue) + Convert.ToDecimal(_value);
    }

    /// <summary>
    /// 生成自增操作的SQL片段
    /// </summary>
    /// <param name="key">字段名</param>
    /// <returns>如：count = count + @count</returns>
    public string ToSqlFragment(string key) => $"{key} = {key} + @{key}";
}