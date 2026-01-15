using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// 字段赋值操作类，实现IMySQLOperation接口
/// 用于设置字段的具体值（如：name = '张三'）
/// </summary>
public class MySQLSetOperation : IMySQLOperation
{
    /// <summary>
    /// 目标值
    /// </summary>
    private object _value;

    /// <summary>
    /// 构造函数，初始化目标值
    /// </summary>
    /// <param name="value">要设置的字段值</param>
    public MySQLSetOperation(object value) => _value = value;

    /// <summary>
    /// 应用赋值操作（直接返回目标值）
    /// </summary>
    /// <param name="currentValue">字段当前值（未使用）</param>
    /// <param name="key">字段名（未使用）</param>
    /// <returns>目标值</returns>
    public object Apply(object currentValue, string key) => _value;

    /// <summary>
    /// 生成赋值操作的SQL片段
    /// </summary>
    /// <param name="key">字段名</param>
    /// <returns>如：name = @name</returns>
    public string ToSqlFragment(string key) => $"{key} = @{key}";
}