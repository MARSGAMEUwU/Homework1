using MiniHttpServer.ORM.Mapping;
using MiniHttpServer.ORM.UnitTests.Fakes;

namespace MiniHttpServer.ORM.UnitTests.Mapping;

[TestClass]
public class EntityMetadataTests
{
    private static string[] Names(EntityMetadata metadata) => metadata.Columns.Select(c => c.ColumnName).ToArray();

    [TestMethod]
    public void Create_SimpleModel_MapsAllPropertiesInDeclarationOrder()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(TestUser), OrmNamingPolicy.LowerCase);

        // Assert
        CollectionAssert.AreEqual(new[] { "id", "name", "email", "age" }, Names(metadata));
        Assert.AreEqual(typeof(TestUser), metadata.EntityType);
    }

    [TestMethod]
    public void Create_ModelWithId_FindsKey()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(TestUser), OrmNamingPolicy.LowerCase);

        // Assert
        Assert.IsNotNull(metadata.Key);
        Assert.AreEqual("Id", metadata.Key!.Property.Name);
        Assert.IsTrue(metadata.Key.IsKey);
        Assert.AreEqual("id", metadata.KeyColumnName);
        CollectionAssert.AreEqual(new[] { "name", "email", "age" }, metadata.NonKeyColumns.Select(c => c.ColumnName).ToArray());
    }

    [TestMethod]
    public void Create_AsIsPolicy_KeepsPropertyNames()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(TestUser), OrmNamingPolicy.AsIs);

        // Assert
        CollectionAssert.AreEqual(new[] { "Id", "Name", "Email", "Age" }, Names(metadata));
        Assert.AreEqual("Id", metadata.KeyColumnName);
    }

    [TestMethod]
    public void Create_LowerCaseIdProperty_IsStillTheKey()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(LowerCaseIdModel), OrmNamingPolicy.LowerCase);

        // Assert
        Assert.IsNotNull(metadata.Key);
        Assert.AreEqual("id", metadata.Key!.ColumnName);
    }

    [TestMethod]
    public void Create_ModelWithoutId_HasNoKey()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(NoKeyModel), OrmNamingPolicy.LowerCase);

        // Assert
        Assert.IsNull(metadata.Key);
        Assert.AreEqual("id", metadata.KeyColumnName);
    }

    [TestMethod]
    public void Create_InheritedProperties_BaseClassColumnsComeFirst()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(DerivedEntity), OrmNamingPolicy.LowerCase);

        // Assert
        CollectionAssert.AreEqual(new[] { "id", "createdby", "title" }, Names(metadata));
    }

    [TestMethod]
    public void Create_ColumnAndIgnoreAttributes_AreApplied()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(AttributesModel), OrmNamingPolicy.LowerCase);

        // Assert
        CollectionAssert.AreEqual(new[] { "id", "full_name" }, Names(metadata));
    }

    [TestMethod]
    public void Create_ColumnAttributeNameIsAlsoSubjectToPolicy()
    {
        // Act
        EntityMetadata asIs = EntityMetadata.Create(typeof(AttributesModel), OrmNamingPolicy.AsIs);

        // Assert
        CollectionAssert.AreEqual(new[] { "Id", "full_name" }, Names(asIs));
    }

    [TestMethod]
    public void Create_ReadOnlyPrivateSetterIndexerAndComplexProperties_AreSkipped()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(NotMappableMembersModel), OrmNamingPolicy.LowerCase);

        // Assert
        CollectionAssert.AreEqual(new[] { "id", "title" }, Names(metadata));
    }

    [TestMethod]
    public void Create_NullableAndEnumProperties_AreMapped()
    {
        // Act
        EntityMetadata nullable = EntityMetadata.Create(typeof(NullableModel), OrmNamingPolicy.LowerCase);
        EntityMetadata roles = EntityMetadata.Create(typeof(RoleModel), OrmNamingPolicy.LowerCase);

        // Assert
        CollectionAssert.AreEqual(new[] { "id", "nickname", "score", "birthday" }, Names(nullable));
        CollectionAssert.AreEqual(new[] { "id", "role", "backup" }, Names(roles));
    }

    [TestMethod]
    public void Create_NothingToMap_ThrowsOrmMappingException()
    {
        // Act / Assert
        AssertEx.Throws<OrmMappingException>(() => EntityMetadata.Create(typeof(NothingToMapModel), OrmNamingPolicy.LowerCase));
    }

    [TestMethod]
    public void Create_TwoPropertiesForOneColumn_ThrowsOrmMappingException()
    {
        // Act
        var ex = AssertEx.Throws<OrmMappingException>(
            () => EntityMetadata.Create(typeof(DuplicateColumnModel), OrmNamingPolicy.LowerCase));

        // Assert
        StringAssert.Contains(ex.Message, "name");
    }

    [TestMethod]
    public void Create_SameNamesDifferentCaseWithAsIs_AreDifferentColumns()
    {
        // Act
        EntityMetadata metadata = EntityMetadata.Create(typeof(DuplicateColumnModel), OrmNamingPolicy.AsIs);

        // Assert
        CollectionAssert.AreEqual(new[] { "Name", "name" }, Names(metadata));
    }

    [TestMethod]
    public void Create_NonLatinPropertyName_ThrowsOrmMappingExceptionWithHint()
    {
        // Act
        var ex = AssertEx.Throws<OrmMappingException>(
            () => EntityMetadata.Create(typeof(CyrillicModel), OrmNamingPolicy.LowerCase));

        // Assert
        StringAssert.Contains(ex.Message, "Имя");
        StringAssert.Contains(ex.Message, "OrmColumn");
    }

    [TestMethod]
    public void Create_ColumnAttributeOnKey_ThrowsOrmMappingException()
    {
        // Act / Assert
        AssertEx.Throws<OrmMappingException>(() => EntityMetadata.Create(typeof(KeyWithAttributeModel), OrmNamingPolicy.LowerCase));
    }

    [TestMethod]
    public void Create_IdOfNonIntType_ThrowsBecauseColumnIdIsReserved()
    {
        // Act / Assert
        AssertEx.Throws<OrmMappingException>(() => EntityMetadata.Create(typeof(GuidIdModel), OrmNamingPolicy.LowerCase));
    }

    [TestMethod]
    public void Create_NullType_ThrowsArgumentNullException()
    {
        AssertEx.Throws<ArgumentNullException>(() => EntityMetadata.Create(null!, OrmNamingPolicy.LowerCase));
    }

    [TestMethod]
    public void ColumnMap_GetAndSetValue_UseTheProperty()
    {
        // Arrange
        EntityMetadata metadata = EntityMetadata.Create(typeof(TestUser), OrmNamingPolicy.LowerCase);
        ColumnMap name = metadata.Columns.Single(c => c.ColumnName == "name");
        var user = new TestUser();

        // Act
        name.SetValue(user, "Alex");

        // Assert
        Assert.AreEqual("Alex", user.Name);
        Assert.AreEqual("Alex", name.GetValue(user));
    }

    [TestMethod]
    public void Provider_SameTypeAndPolicy_ReturnsCachedInstance()
    {
        // Act
        EntityMetadata first = EntityMetadataProvider.Get<TestUser>(OrmNamingPolicy.LowerCase);
        EntityMetadata second = EntityMetadataProvider.Get(typeof(TestUser), OrmNamingPolicy.LowerCase);

        // Assert
        Assert.AreSame(first, second);
    }

    [TestMethod]
    public void Provider_DifferentPolicies_AreCachedSeparately()
    {
        // Act
        EntityMetadata lower = EntityMetadataProvider.Get<TestProduct>(OrmNamingPolicy.LowerCase);
        EntityMetadata asIs = EntityMetadataProvider.Get<TestProduct>(OrmNamingPolicy.AsIs);

        // Assert
        Assert.AreNotSame(lower, asIs);
        Assert.AreEqual("price", lower.Columns[2].ColumnName);
        Assert.AreEqual("Price", asIs.Columns[2].ColumnName);
    }

    [TestMethod]
    public void Provider_ParallelCalls_AllGetWorkingMetadata()
    {
        // Act
        EntityMetadata[] results = Enumerable.Range(0, 64)
            .AsParallel()
            .Select(_ => EntityMetadataProvider.Get<RichModel>(OrmNamingPolicy.LowerCase))
            .ToArray();

        // Assert
        Assert.IsTrue(results.All(r => r.Columns.Count == 6));
    }
}
