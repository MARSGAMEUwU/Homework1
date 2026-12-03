using MiniHttpServer.ORM.Mapping;

namespace MiniHttpServer.ORM.UnitTests.Fakes;

public class TestUser
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public int Age { get; set; }
}

public class TestProduct
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }
}

public class NullableModel
{
    public int Id { get; set; }

    public string? Nickname { get; set; }

    public int? Score { get; set; }

    public DateTime? Birthday { get; set; }
}

public enum Role
{
    Guest = 0,
    User = 1,
    Admin = 2
}

public class RoleModel
{
    public int Id { get; set; }

    public Role Role { get; set; }

    public Role? Backup { get; set; }
}

public class RichModel
{
    public int Id { get; set; }

    public Guid Token { get; set; }

    public DateOnly Day { get; set; }

    public long Big { get; set; }

    public bool Active { get; set; }

    public double Ratio { get; set; }
}

public class BaseEntity
{
    public int Id { get; set; }

    public string CreatedBy { get; set; } = string.Empty;
}

public class DerivedEntity : BaseEntity
{
    public string Title { get; set; } = string.Empty;
}

public class AttributesModel
{
    public int Id { get; set; }

    [OrmColumn("full_name")]
    public string Name { get; set; } = string.Empty;

    [OrmIgnore]
    public string Temporary { get; set; } = string.Empty;
}

public class NotMappableMembersModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public int Computed => 1;

    public string Secret { get; private set; } = string.Empty;

    public List<TestUser> Children { get; set; } = new();

    public TestUser? Owner { get; set; }

    public string this[int index] => string.Empty;
}

public class NoKeyModel
{
    public string Title { get; set; } = string.Empty;
}

public class LowerCaseIdModel
{
    public int id { get; set; }

    public string title { get; set; } = string.Empty;
}

public class OnlyIdModel
{
    public int Id { get; set; }
}

public class NothingToMapModel
{
    public List<int> Items { get; set; } = new();
}

public class DuplicateColumnModel
{
    public string Name { get; set; } = string.Empty;

    [OrmColumn("name")]
    public string Title { get; set; } = string.Empty;
}

public class KeyWithAttributeModel
{
    [OrmColumn("user_id")]
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class GuidIdModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class CyrillicModel
{
    public int Id { get; set; }

    public string Имя { get; set; } = string.Empty;
}
