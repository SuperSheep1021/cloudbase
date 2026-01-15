using System;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// MySQL字段操作接口（对齐 LeanCloud ILCOperation）
/// 定义字段操作的核心方法：应用操作、生成SQL片段
/// </summary>
public interface IMySQLOperation
{
    /// <summary>
    /// 应用操作到字段当前值
    /// </summary>
    /// <param name="currentValue">字段当前值</param>
    /// <param name="key">字段名</param>
    /// <returns>操作后的新值</returns>
    object Apply(object currentValue, string key);

    /// <summary>
    /// 生成操作对应的SQL片段
    /// </summary>
    /// <param name="key">字段名</param>
    /// <returns>SQL片段（如：name = @name）</returns>
    string ToSqlFragment(string key);
}