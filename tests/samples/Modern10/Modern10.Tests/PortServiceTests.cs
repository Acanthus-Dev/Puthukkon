using System;
using System.Threading.Tasks;
using Modern10.WebApi;
using Xunit;

namespace Modern10.Tests
{
    public class PortServiceTests
    {
        [Fact]
        public async Task Find_caches_the_port()
        {
            var service = new PortService();

            Assert.Same(service.Find(1, "NL"), service.Find(1, "NL"));
            Assert.Equal(1, service.Count());
            Assert.Equal(1, await service.CountAsync());
        }

        [Theory]
        [InlineData(null)]
        [InlineData(" ")]
        public void Find_needs_a_country(string country)
        {
            var error = Assert.ThrowsAny<ArgumentException>(() => new PortService().Find(1, country));
            Assert.Equal("country", error.ParamName);
        }

        [Fact]
        public void Find_rejects_negative_ids()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new PortService().Find(-1, "NL"));
        }
    }
}
