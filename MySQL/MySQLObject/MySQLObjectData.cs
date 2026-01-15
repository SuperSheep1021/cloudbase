using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

/// <summary>
/// MySQLObject的核心数据容器类
/// 存储表名、主键ID、创建时间和自定义属性
/// </summary>
public class MySQLObjectData
{
    /// <summary>
    /// 数据表名称
    /// </summary>
    public string TableName { get; set; }

    /// <summary>
    /// 记录主键ID
    /// </summary>
    public string Id { get; set; }

    /// <summary>
    /// 记录主键ID
    /// </summary>
    public string Openid { get; set; }

    /// <summary>
    /// 记录创建时间
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 自定义属性字典（字段名 → 字段值）
    /// </summary>
    public Dictionary<string, object> CustomProperties { get; set; } = new Dictionary<string, object>();
}