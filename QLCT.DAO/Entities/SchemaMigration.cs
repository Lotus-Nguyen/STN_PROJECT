using System;

namespace QLCT.DAO.Entities;

public partial class SchemaMigration
{
    public string Version { get; set; } = null!;

    public string ScriptName { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime AppliedAt { get; set; }
}
