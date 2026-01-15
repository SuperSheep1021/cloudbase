// 删除字段操作（对应 LCDeleteOperation）
using System;

/// <summary>
/// 字段删除操作类，实现IMySQLOperation接口
/// 用于将字段置为NULL（如：name = NULL）
/// </summary>
public class MySQLDeleteOperation : IMySQLOperation
{
    /// <summary>
    /// 应用删除操作（返回null）
    /// </summary>
    /// <param name="currentValue">字段当前值（未使用）</param>
    /// <param name="key">字段名（未使用）</param>
    /// <returns>null</returns>
    public object Apply(object currentValue, string key) => null;

    /// <summary>
    /// 生成删除操作的SQL片段
    /// </summary>
    /// <param name="key">字段名</param>
    /// <returns>如：name = NULL</returns>
    public string ToSqlFragment(string key) => $"{key} = NULL";
}