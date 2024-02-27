using Xunit;
using SemanticSearch.Server.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Helpers;

namespace SemanticSearch.Tests
{
    public class SearchTest
    {
        private readonly SearchController _controller;

        public SearchTest()
        {
            // Create mock dependencies
            var searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            var stopWordFilterMock = new Mock<IStopWordFilter>();
            var metaDataRepositoryMock = new Mock<IMetadataRepository>();
            var loggerMock = new Mock<ILogger<SearchController>>();

            // Create instance of SearchController with mock dependencies
            _controller = new SearchController(searchTableRepositoryMock.Object,
                stopWordFilterMock.Object,
                metaDataRepositoryMock.Object,
                loggerMock.Object);
        }

        [Fact]
        public async Task SearchDocuments_NullSearchString_ReturnsBadRequest()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments(null);

            // Assert
            Assert.IsType<BadRequestResult>(result);
        }

        [Fact]
        public async Task SearchDocuments_EmptySearchString_ReturnsBadRequest()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments("");

            // Assert
            Assert.IsType<BadRequestResult>(result);
        }
    }
}
