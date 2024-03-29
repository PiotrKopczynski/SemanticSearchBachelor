using Xunit;
using SemanticSearch.Server.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SemanticSearch.Server.DAL;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Nest;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Tests
{
    public class SearchTest
    {
        private readonly SearchController _controller;
        public class SearchResult
        {
            public List<Document> Documents { get; set; }
        }

        public class Document
        {
            // Define properties of Document if needed
        }
        public SearchTest()
        {
            // Create mock dependencies
            var searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            var metaDataRepositoryMock = new Mock<IMetadataRepository>();
            var loggerMock = new Mock<ILogger<SearchController>>();

            // Create instance of SearchController with mock dependencies
            _controller = new SearchController(searchTableRepositoryMock.Object,
                metaDataRepositoryMock.Object,
                loggerMock.Object);
        }

        [Fact]
        public async Task SearchDocuments_NullSearchString_ReturnsNotFound()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments(null);

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        [Fact]
        public async Task SearchDocuments_EmptySearchString_ReturnsNotFound()
        {
            // Act
            IActionResult result = await _controller.SearchDocuments("");

            // Assert
            Assert.IsType<NotFoundObjectResult>(result);
        }

        /*
        [Fact]
        public async Task SearchDocuments_SingleCharacterSearchString_ReturnsOk()
        {
            // Arrange
            string searchString = "a"; // Single character search string
            var expectedResult = new SearchResult { Documents = new List<Document>() }; // Mocked search result
            List<string> idList = new List<string>();
            int pageNumber = 1;
            int pageSize = 10;

            // Set up the mock repository to return the predefined result
            var searchTableRepositoryMock = new Mock<ISearchTableRepository>();
            // Dummy search response
            ISearchResponse<SearchTableResult> dummySearchResponse = new SearchResponse<SearchTableResult>();
            searchTableRepositoryMock.Setup(repo => repo.Search(It.IsAny<string>(), idList, pageNumber, pageSize)).ReturnsAsync(dummySearchResponse);

            // Instance of SearchController with the mocked searchTableRepository
            var controller = new SearchController(searchTableRepositoryMock.Object,
                new Mock<IMetadataRepository>().Object,
                new Mock<ILogger<SearchController>>().Object);

            // Act
            IActionResult result = await controller.SearchDocuments(searchString);

            // Assert
            Assert.IsType<OkObjectResult>(result);
        }
        */

        [Fact]
        public void SearchDocuments_ParallelExecution()
        {
            // Arrange
            string[] searchStrings = { "apple", "banana", "orange" }; // Add more search strings as needed

            // Act
            var results = new ConcurrentBag<IActionResult>();

            // Execute requests in parallel
            Parallel.ForEach(searchStrings, searchString =>
            {
                var result = _controller.SearchDocuments(searchString).Result;
                results.Add(result);
            });

            // Assert
            foreach (var result in results)
            {
                // Add assertions here
                Assert.NotNull(result);
            }
        }



    }
}
