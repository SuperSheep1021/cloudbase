using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

[Serializable]
public class Users : MySQLObject
{
    public Users() : base("users") { }

    [Column("name")]
    public string Name
    {
        get => this["name"] as string ?? string.Empty;
        set => this["name"] = value;
    }

    [Column("pop")]
    public string Pop
    {
        get => this["pop"] as string ?? string.Empty;
        set => this["pop"] = value;
    }
}
