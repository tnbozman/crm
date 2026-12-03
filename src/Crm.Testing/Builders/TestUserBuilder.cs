using Bogus;
using Crm.Testing.Auth;

namespace Crm.Testing.Builders;

/// <summary>Builds synthetic users (Bogus): never real people, never classified or CUI data.</summary>
public sealed class TestUserBuilder
{
    private readonly Faker faker = new("en_AU");
    private readonly List<string> roles = [];
    private readonly List<Guid> teamIds = [];
    private readonly List<Guid> businessUnitIds = [];
    private readonly List<KeyValuePair<string, string>> otherClaims = [];
    private Guid? id;

    /// <summary>Signs in as an existing user, for endpoints that read the user's own record.</summary>
    public TestUserBuilder WithId(Guid value)
    {
        id = value;
        return this;
    }

    public TestUserBuilder WithRoles(params string[] names)
    {
        roles.AddRange(names);
        return this;
    }

    public TestUserBuilder WithTeams(params Guid[] ids)
    {
        teamIds.AddRange(ids);
        return this;
    }

    public TestUserBuilder WithBusinessUnits(params Guid[] ids)
    {
        businessUnitIds.AddRange(ids);
        return this;
    }

    /// <summary>Adds a session claim, for example the identity provider the user signed in through.</summary>
    public TestUserBuilder WithClaim(string type, string value)
    {
        otherClaims.Add(new(type, value));
        return this;
    }

    public TestUser Build() =>
        new(id ?? faker.Random.Guid(), faker.Name.FullName(), faker.Internet.ExampleEmail(), [.. roles], [.. teamIds], [.. businessUnitIds])
        {
            OtherClaims = [.. otherClaims],
        };
}
