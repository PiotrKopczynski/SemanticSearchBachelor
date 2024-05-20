using FluentAssertions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SemanticSearch.Server.DTO;
using SemanticSearch.Server.Models;
using System.Text;
using Xunit.Abstractions;

namespace SemanticSearch.IntegrationTests;

public class DocumentControllerIntegrationTests : IDisposable
{
    private readonly SemanticSearchWebApplicationFactory _app;
    private readonly string _documentKey = "document";
    private readonly string _uploadDocumentUri = "api/Document/UploadDocument";
    private readonly ITestOutputHelper _output;

    public DocumentControllerIntegrationTests(ITestOutputHelper output)
    {
        _app = new SemanticSearchWebApplicationFactory();
        _output = output;
    }

    // This class should not have a finalizer implemented since it is a test class,
    // we can therefore ignore this warning
#pragma warning disable CA1816 // Dispose methods should call SuppressFinalize
    public void Dispose()
#pragma warning restore CA1816 // Dispose methods should call SuppressFinalize
    {
        _app.Dispose();
    }

    private static async Task DeleteDocument(HttpClient client, string documentId)
    {
        var response = await client.DeleteAsync($"api/Document/DeleteDocumentVersion?documentId={documentId}&ownerId=1234");
        response.EnsureSuccessStatusCode();
    }

    private MultipartFormDataContent CreateUploadDocumentRequestContent(string filePath, string title, string mimeType)
    {
        var requestContent = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(File.ReadAllBytes(filePath));
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(mimeType);

        // Add the file as the document input of the request
        requestContent.Add(fileContent, _documentKey, filePath);
        // Add the title property of UploadDocumentDTO
        requestContent.Add(new StringContent(title), "title");

        return requestContent;
    }

    [Fact]
    public async Task UploadDocument_PlainTextDocument_IsSuccessful()
    {
        // Arrange
        using var client = _app.CreateClient();
        // TODO: Maybe add some edges to the request
        var requestContent = CreateUploadDocumentRequestContent("Resources/test.txt", "Plain text test", "text/plain");

        // Act 
        var response = await client.PostAsync(_uploadDocumentUri, requestContent);

        // Assert
        response.EnsureSuccessStatusCode();
        var uploadDocumentId = await response.Content.ReadAsStringAsync();

        // Wait some time to ensure that the document is uploaded
        await Task.Delay(5000);

        // Cleanup
        await DeleteDocument(client, uploadDocumentId);
    }

    [Fact]
    public async Task UploadDocument_WordDocument_IsSuccessful()
    {
        // Arrange
        using var client = _app.CreateClient();
        var requestContent = CreateUploadDocumentRequestContent("Resources/test.docx", "Word test", "application/vnd.openxmlformats-officedocument.wordprocessingml.document");

        // Act 
        var response = await client.PostAsync(_uploadDocumentUri, requestContent);

        // Assert
        response.EnsureSuccessStatusCode();
        var uploadDocumentId = await response.Content.ReadAsStringAsync();

        // Wait some time to ensure that the document is uploaded
        await Task.Delay(5000);

        // Cleanup
        await DeleteDocument(client, uploadDocumentId);
    }

    [Fact]
    public async Task UploadDocument_PDFDocument_IsSuccessful()
    {
        // Arrange
        using var client = _app.CreateClient();
        var requestContent = CreateUploadDocumentRequestContent("Resources/test.pdf", "PDF test", "application/pdf");

        // Act 
        var response = await client.PostAsync(_uploadDocumentUri, requestContent);

        // Assert
        response.EnsureSuccessStatusCode();
        var uploadDocumentId = await response.Content.ReadAsStringAsync();

        // Wait some time to ensure that the document is uploaded
        await Task.Delay(5000);

        // Cleanup
        await DeleteDocument(client, uploadDocumentId);
    }

    [Fact]
    public async Task UploadDocument_ImageDocument_IsSuccessful()
    {
        // Arrange
        using var client = _app.CreateClient();
        var requestContent = CreateUploadDocumentRequestContent("Resources/test.PNG", "Image test", "image/png");

        // Act 
        var response = await client.PostAsync(_uploadDocumentUri, requestContent);

        // Assert
        response.EnsureSuccessStatusCode();
        var uploadDocumentId = await response.Content.ReadAsStringAsync();

        // Wait some time to ensure that the document is uploaded
        await Task.Delay(5000);

        // Cleanup
        await DeleteDocument(client, uploadDocumentId);
    }

    [Fact]
    public async Task GetDocumentFile_OnUploadedDocument_IsSuccessful()
    {
        // Arrange
        using var client = _app.CreateClient();

        // Act 
        var response = await client.GetAsync($"api/Document/GetDocumentFile?id=98ec117e-37c1-4006-9da1-25840e9e9686");

        // Assert
        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task CreateNewVersionOfDocumentThenDeleteAllVersions_AreSuccessfull()
    {
        // Arrange
        using var client = _app.CreateClient();
        var uploadRequestContent = CreateUploadDocumentRequestContent("Resources/test.txt", "Update document test", "text/plain");
        var updateRequestContent = CreateUploadDocumentRequestContent("Resources/test.pdf", "Update document test", "application/pdf");
        var uploadResponse = await client.PostAsync(_uploadDocumentUri, uploadRequestContent);
        var uploadDocumentId = await uploadResponse.Content.ReadAsStringAsync();

        // Wait some time to ensure that the document is uploaded
        await Task.Delay(5000);

        // Act
        var getMetadataResponse = await client.GetAsync($"api/Document/GetDocumentMetadata?id={uploadDocumentId}");
        var getMetadataReponseContent = await getMetadataResponse.Content.ReadAsStringAsync();

        // Extract the document properties from the metadata
        var jsonObject = JObject.Parse(getMetadataReponseContent);
        var documentProperties = (jsonObject["documentProperties"]?.ToObject<Dictionary<string, object>>()) 
            ?? throw new InvalidOperationException("Documentproperties were null");

        var versionId = documentProperties["versionId"];

        foreach(var keyValuePair in documentProperties)
        {
            if (keyValuePair.Value == null ) 
            {
                throw new InvalidOperationException("One of the values in documentproperties were null");
            }

            // Need to add each key value pair to the DocumentProperties dictionary for the update request
            string inputName = $"DocumentProperties[{keyValuePair.Key}]";

            // The value is not null here so we can disable warning
#pragma warning disable CS8604 // Possible null reference argument.
            updateRequestContent.Add(new StringContent(keyValuePair.Value.ToString()), inputName);
#pragma warning restore CS8604 // Possible null reference argument.
        }

        var updateResponse = await client.PatchAsync("api/document/UpdateDocumentFile", updateRequestContent);

        // Assert
        updateResponse.EnsureSuccessStatusCode();

        // TODO: Maybe get the metadata of the uploaded and updated document to see if the metadata is correct for both

        // Wait some time to ensure that the updated document is uploaded
        await Task.Delay(5000);

        // Cleanup
        var deleteResponse = await client.DeleteAsync($"api/Document/DeleteAllDocumentVersions?versionId={versionId}");
        deleteResponse.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task SearchDocuments_WithDifferentSearchFilters_ReturnsCorrectDocuments()
    {
        // TODO: Maybe create searchfilter with tag ids and related vertices
        // Arrange
        using var client = _app.CreateClient();
        var searchUri = "api/Document/SearchDocuments?searchString=&semanticSearch=false";

        var imageSearchDTO = new SearchDTO { DocumentPropertyFilters = new Dictionary<string, object?>() { { "isTextDocument", false } } };
        var timeSearchDTO = new SearchDTO { FromDate = "2024-05-15T15:08:00Z", ToDate = "2024-05-15T15:09:13Z" };
        var imageSearchContent =  new StringContent(JsonConvert.SerializeObject(imageSearchDTO), Encoding.UTF8, "application/json");
        var timeSearchContent = new StringContent(JsonConvert.SerializeObject(timeSearchDTO), Encoding.UTF8, "application/json");

        var expectedImageSearchResults = new List<string>() { "d1facb9a-8250-4ac3-9a53-069ae6f16903" };
        var expectedTimeSearchResults = new List<string>() { "d1facb9a-8250-4ac3-9a53-069ae6f16903", "83529e04-9ea1-49ae-bba6-eba76d776274" };
        var expectedTextSearchResults = new List<string>() { "98ec117e-37c1-4006-9da1-25840e9e9686" };

        // Act
        var imageSearchResponse = await client.PostAsync(searchUri, imageSearchContent);
        var timeSearchResponse = await client.PostAsync(searchUri, timeSearchContent);
        var textSearchResponse = await client.PostAsync("api/Document/SearchDocuments?searchString=Nipsey Hussle&semanticSearch=false", null);

        // Assert
        imageSearchResponse.EnsureSuccessStatusCode();
        timeSearchResponse.EnsureSuccessStatusCode();
        textSearchResponse.EnsureSuccessStatusCode();

        var imageSearchReponseContent = await imageSearchResponse.Content.ReadAsStringAsync();
        var timeSearchResponseContent = await timeSearchResponse.Content.ReadAsStringAsync();
        var textSearchResponseContent = await textSearchResponse.Content.ReadAsStringAsync();   

        var imageSearchJsonObject = JObject.Parse(imageSearchReponseContent);
        var timeSearchJsonObject = JObject.Parse(timeSearchResponseContent);
        var textSearchJsonObject = JObject.Parse(textSearchResponseContent);

        // Get the SearchTableResult from the respons JSON object
        var imageSearchResults = (imageSearchJsonObject["documentList"]?.ToObject<List<SearchTableResult>>())
            ?? throw new InvalidOperationException("Search results were null");
        var timeSearchResults = (timeSearchJsonObject["documentList"]?.ToObject<List<SearchTableResult>>())
            ?? throw new InvalidOperationException("Search results were null");
        var textSearchResults = (textSearchJsonObject["documentList"]?.ToObject<List<SearchTableResult>>())
            ?? throw new InvalidOperationException("Search results were null");

        // Get the document IDs from the search results
        var imageSearchResultsIds = imageSearchResults.Select(x => x.id).ToList();
        var timeSearchResultsIds = timeSearchResults.Select(x => x.id).ToList();
        var textSearchResultsIds = textSearchResults.Select(x => x.id).ToList();

        imageSearchResultsIds.Should().BeEquivalentTo(expectedImageSearchResults);
        timeSearchResultsIds.Should().BeEquivalentTo(expectedTimeSearchResults);
        textSearchResultsIds.Should().BeEquivalentTo(expectedTextSearchResults);
    }
}