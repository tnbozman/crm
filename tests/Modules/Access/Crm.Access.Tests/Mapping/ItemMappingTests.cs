using Crm.Access.Mapping;
using Crm.Access.Models;
using Shouldly;
using Xunit;

namespace Crm.Access.Tests.Mapping;

public sealed class ItemMappingTests
{
    [Fact]
    public void ToResponse_CopiesIdNameAndCreatedAt()
    {
        var item = new Item(Guid.CreateVersion7(), "Example", DateTimeOffset.UnixEpoch);

        var response = item.ToResponse();

        response.Id.ShouldBe(item.Id);
        response.Name.ShouldBe("Example");
        response.CreatedAt.ShouldBe(DateTimeOffset.UnixEpoch);
    }
}
