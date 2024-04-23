using Gremlin.Net.Driver;
using Moq;
using SemanticSearch.Server.DAL;
using SemanticSearch.Server.Models;
using SemanticSearch.Server.Services;
using System.Collections.ObjectModel;

namespace SemanticSearch.Tests.DAL
{
    public class MetadataRepositoryTests
    {
        private readonly Mock<IGremlinService> _gremlinServiceMock;
        private readonly MetadataRepository _metadataRepository;
        // Arrange
        private readonly ResultSet<dynamic> _gremlinResult = new(
            new ReadOnlyCollection<dynamic>([new Dictionary<string, object> {
                { "title", "test"},
                { "isSomething", false},
                { "someNumber", 2 } }]),
            new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));
        private readonly ResultSet<dynamic> _emptyGremlinResult = new(
            new ReadOnlyCollection<dynamic>([]),
            new ReadOnlyDictionary<string, object>(new Dictionary<string, object>()));
        private readonly string _label = "testLabel";
        private readonly string _id = "testId";
        private readonly string _fromDate = "2024-03-21T12:39:51";
        private readonly string _toDate = "2024-03-23T12:39:51";
        private readonly Dictionary<string, object?> _propertyFilters = new() { 
            { "test", "someFilter" }, 
            { "differentTest", "differentFilter" } };
        private readonly List<string> _tagIds = ["1", "2", "3"];

        public MetadataRepositoryTests()
        {
            _gremlinServiceMock = new Mock<IGremlinService>();
            _metadataRepository = new MetadataRepository(_gremlinServiceMock.Object);
        }

        [Fact]
        public async Task GetEntityProperties_CreatesCorrectGremlinQuery_ReturnsCorrectProperties()
        {
            // Arrange
            _gremlinServiceMock.Setup(_ => _.ExecuteGremlinQueryAsync($"g.V().hasLabel('{_label}').has('id', '{_id}').valueMap(true)"))
                .ReturnsAsync(_gremlinResult);
            Dictionary<string, object> expectedResult = new()
            {
                { "title", "test"},
                { "isSomething", false},
                { "someNumber", 2 } };

            // Act 
            Dictionary<string, object>? result = await _metadataRepository.GetEntityProperties(_id, _label);

            // Assert
            Assert.IsType<Dictionary<string, object>>(result);
            Assert.Equal(expectedResult, result);
        }

        [Fact]
        public async Task GetEntityProperties_GremlinQueryReturnsNull_ReturnsNull()
        {
            // Act 
            Dictionary<string, object>? result = await _metadataRepository.GetEntityProperties(_id, _label);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task GetEntityProperties_GremlinQueryReturnsEmpty_ReturnsNull()
        {
            // Arrange 
            _gremlinServiceMock.Setup(_ => _.ExecuteGremlinQueryAsync(It.IsAny<string>())).ReturnsAsync(_emptyGremlinResult);

            // Act 
            Dictionary<string, object>? result = await _metadataRepository.GetEntityProperties(_id, _label);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public async Task SetEntityProperties_CreatesCorrectGremlinQuery()
        {
            // Arrange 
            _gremlinServiceMock.Setup(_ => _.ExecuteGremlinQueryAsync(It.IsAny<string>())).Callback<string>(query =>
            {
                // Assert
                Assert.Equal($"g.V().hasLabel('{_label}').has('id', '{_id}')" +
                $".property('name', 'stitch').property('age', '2')", query);
            });
            Dictionary<string, object> properties = new() { { "name", "stitch" }, { "age", 2 } };

            // Act
            await _metadataRepository.SetEntityProperties(_label, _id, properties);
        }

        [Fact]
        public async Task FilterSearch_WithRelatedVertices_CreatesCorrectGremlinQuery()
        {
            // Arrange
            List<VertexIdentificator> relatedVertices = [new VertexIdentificator { Id = "vertexId", Label = "vertexLabel" }];
            string expectedQuery = "g.V().or(hasLabel('vertexLabel').has('id', 'vertexId'),).repeat(out()).until(hasLabel('document')" +
                ".has('test', 'someFilter').has('differentTest', 'differentFilter')" +
                ".has('creationTimestamp', between('2024-03-21T12:39:51', '2024-03-23T12:39:51')).out()" +
                ".or(hasLabel('testLabelTag').has('id', '1')hasLabel('testLabelTag').has('id', '2')hasLabel('testLabelTag').has('id', '3'))).values('id')";
            _gremlinServiceMock.Setup(_ => _.ExecuteGremlinQueryAsync(expectedQuery)).ReturnsAsync(_gremlinResult);

            // Act
            var result = await _metadataRepository.FilterSearch(_label, relatedVertices, _fromDate, _toDate, _propertyFilters, _tagIds);

            // Assert
            Assert.Equal(_gremlinResult, result);
        }

        [Fact]
        public async Task FilterSearch_WithoutRelatedVertices_CreatesCorrectGremlinQuery()
        {
            // Arrange
            string expectedQuery = "g.V().hasLabel('testLabel').has('test', 'someFilter').has('differentTest', 'differentFilter')" +
                ".has('creationTimestamp', between('2024-03-21T12:39:51', '2024-03-23T12:39:51')).where(out().or(hasLabel('testLabelTag')" +
                ".has('id', '1')hasLabel('testLabelTag').has('id', '2')hasLabel('testLabelTag').has('id', '3'))).values('id').range(0, 1000)";
            _gremlinServiceMock.Setup(_ => _.ExecuteGremlinQueryAsync(expectedQuery)).ReturnsAsync(_gremlinResult);

            // Act
            var result = await _metadataRepository.FilterSearch(_label, null, _fromDate, _toDate, _propertyFilters, _tagIds);

            // Assert
            Assert.Equal(_gremlinResult, result);
        }
    }
}
