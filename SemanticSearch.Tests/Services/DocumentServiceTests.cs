using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Kernel.Pdf.Canvas.Parser;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using SemanticSearch.Server.CustomExceptions;
using SemanticSearch.Server.Services;

namespace SemanticSearch.Tests.Services
{
    public class DocumentServiceTests
    {
        private readonly Mock<ILogger<DocumentService>> _loggerMock;
        private readonly Mock<IImageAnalysisService> _imageAnalysisServiceMock;
        private readonly DocumentService _documentService;
        private readonly Mock<IFormFile> _documentMock;

        public DocumentServiceTests()
        {
            // Create mock dependencies 
            _loggerMock = new Mock<ILogger<DocumentService>>();
            _imageAnalysisServiceMock = new Mock<IImageAnalysisService>();
            _documentMock = new Mock<IFormFile>();

            _documentService = new DocumentService(_loggerMock.Object, _imageAnalysisServiceMock.Object);
        }

        private static bool StreamIsValidPDF(Stream pdfStream, string expectedText)
        {
            try
            {
                // Try to create a valid PDF document from the stream
                using PdfReader pdfReader = new(pdfStream);
                using PdfDocument pdfDocument = new(pdfReader);

                string textResult = string.Empty;
                ITextExtractionStrategy strat = new LocationTextExtractionStrategy();

                // Read the text inside the PDF document
                for (int i = 1; i <= pdfDocument.GetNumberOfPages(); i++)
                {
                    textResult += PdfTextExtractor.GetTextFromPage(pdfDocument.GetPage(i), strat);
                }

                textResult = textResult.Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Replace("\b", " ");

                if (textResult == expectedText)
                {
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch (Exception)
            {
                // Return false if we can not create a valid PDF document
                return false; 
            }
        }

        [Fact]
        public async Task TextFromDocument_WordDocument_ReturnsCorrectTextAndTrue()
        {
            // Arrange 
            using Stream wordDocumentStream = new FileStream("Services/Resources/test.docx", FileMode.Open, FileAccess.Read);
            _documentMock.Setup(_ => _.ContentType).Returns("application/vnd.openxmlformats-officedocument.wordprocessingml.document");
            _documentMock.Setup(_ => _.OpenReadStream()).Returns(wordDocumentStream);

            // Act
            var result = await _documentService.TextFromDocument(_documentMock.Object);

            // Assert
            Assert.IsType<(string, bool)>(result);
            (string textResult, bool isTextDocument) = result;
            Assert.True(isTextDocument);
            Assert.Equal("Evaluation Only. Created with Aspose.Words. Copyright 2003-2024 Aspose Pty Ltd. " +
                "Dette er en test Created with an evaluation copy of Aspose.Words. To remove all limitations, " +
                "you can use Free Temporary License https://purchase.aspose.com/temporary-license/  ", textResult);
        }

        [Fact]
        public async Task TextFromDocument_PlainTextDocument_ReturnsCorrectTextAndTrue()
        {
            // Arrange 
            using Stream plainTextDocumentStream = new FileStream("Services/Resources/test.txt", FileMode.Open, FileAccess.Read);
            _documentMock.Setup(_ => _.ContentType).Returns("text/plain");
            _documentMock.Setup(_ => _.OpenReadStream()).Returns(plainTextDocumentStream);

            // Act
            var result = await _documentService.TextFromDocument(_documentMock.Object);

            // Assert
            Assert.IsType<(string, bool)>(result);
            (string textResult, bool isTextDocument) = result;
            Assert.True(isTextDocument);
            Assert.Equal("Dette er en test", textResult);
        }

        [Fact]
        public async Task TextFromDocument_PDFDocument_ReturnsCorrectTextAndTrue()
        {
            // Arrange 
            using Stream pdfDocumentStream = new FileStream("Services/Resources/test.pdf", FileMode.Open, FileAccess.Read);
            _documentMock.Setup(_ => _.ContentType).Returns("application/pdf");
            _documentMock.Setup(_ => _.OpenReadStream()).Returns(pdfDocumentStream);

            // Act
            var result = await _documentService.TextFromDocument(_documentMock.Object);

            // Assert
            Assert.IsType<(string, bool)>(result);
            (string textResult, bool isTextDocument) = result;
            Assert.True(isTextDocument);
            Assert.Equal("Dette er en test ", textResult);
        }

        [Fact]
        public async Task TextFromDocument_UnsupportedDocument_ThrowsCorrectException()
        {
            // Arrange 
            using Stream stream = new MemoryStream([1, 2, 3]);
            _documentMock.Setup(_ => _.ContentType).Returns("invalid/invalid");
            _documentMock.Setup(_ => _.OpenReadStream()).Returns(stream);

            // Assert
            var exception = await Assert.ThrowsAsync<UnsupportedDocumentException>(() => _documentService.TextFromDocument(_documentMock.Object));
            Assert.Equal("The document type provided for text extraction is not supported", exception.Message);
        }

        [Fact]
        public void FilterStopWords_ReturnsFilteredText()
        {
            // Arrange
            _documentService.ReadStopWords("Services/Resources/testFilter.txt");

            // Act
            var result = _documentService.FilterStopWords("Denne setningen burde filtreres riktig. Det er noen unødvendige ord");

            // Assert
            Assert.Equal("setningen burde filtreres riktig noen unødvendige ord", result);
        }

        [Fact]
        public async Task GeneratePDF_WordDocument_ReturnsCorrectPDFStream()
        {
            // Arrange 
            using Stream wordDocumentStream = new FileStream("Services/Resources/test.docx", FileMode.Open, FileAccess.Read);

            // Act
            var result = await _documentService.GeneratePDF(wordDocumentStream, "application/msword");

            // Assert 
            Assert.True(StreamIsValidPDF(result, "Evaluation Only. Created with Aspose.Words. Copyright 2003-2024 Aspose Pty  Ltd. " +
                "Dette er en test Created with an evaluation copy of Aspose.Words. To remove all limitations,  you can use Free " +
                "Temporary License https://purchase.aspose.com/temporary- license/"));
        }

        [Fact]
        public async Task GeneratePDF_PlainTextDocument_ReturnsCorrectPDFStream()
        {
            // Arrange 
            using Stream plainTextDocumentStream = new FileStream("Services/Resources/test.txt", FileMode.Open, FileAccess.Read);

            // Act
            var result = await _documentService.GeneratePDF(plainTextDocumentStream, "text/plain");

            // Assert 
            Assert.True(StreamIsValidPDF(result, "Dette er en test"));
        }

        [Fact]
        public async Task GeneratePDF_UnsupportedDocument_ThrowsCorrectException()
        {
            // Arrange 
            using Stream stream = new MemoryStream([1, 2, 3]);

            // Assert
            var exception = await Assert.ThrowsAsync<UnsupportedDocumentException>(() => _documentService.GeneratePDF(stream, "wrong/wrong"));
            Assert.Equal("The document type provided for PDF generation is not supported", exception.Message);
        }
    }
}
