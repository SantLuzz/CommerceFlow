using CommerceFlow.Common.Http;
using ErrorOr;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Inventory.UnitTests;

public class HttpErrorMappingTests
{
    [Fact]
    public void ConflictMapsToHttp409()
    {
        var result = ErrorOrHttpMapper.ToHttpResult([Error.Conflict("Inventory.DuplicateSku", "SKU exists.")]);
        Assert.Equal(StatusCodes.Status409Conflict, Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode);
    }
}
