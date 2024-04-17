using Aspose.Words;
using Azure.AI.Vision.ImageAnalysis;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Layout;
using SemanticSearch.Server.CustomExceptions;

namespace SemanticSearch.Server.Services
{
    /// <summary>
    /// Service used for manipulating documents.
    /// </summary>
    public class DocumentService : IDocumentService
    {
        private readonly ILogger<DocumentService> _logger;
        private readonly IImageAnalysisService _imageAnalysisService;
        private static HashSet<string>? _stopWordSet;
        public DocumentService(ILogger<DocumentService> logger, IImageAnalysisService imageAnalysisService)
        {
            _logger = logger;
            _imageAnalysisService = imageAnalysisService;
            ReadStopWords("StopWordList-ENG-NO.txt"); // TODO: Add error check in case there is a problem with the txt file
        }

        public async Task<(string, bool)> TextFromDocument(IFormFile document)
        {
            string textResult = string.Empty;
            bool isTextDocument = true;

            // Extract text based on the document type
            switch (document.ContentType.ToLower())
            {
                case "image/png" or "image/jpeg":
                    isTextDocument = false;
                    // Create a read stream from the file
                    using (Stream stream = document.OpenReadStream())
                    {
                        var ocrResult = await _imageAnalysisService.PerformOCR(stream);
                        if (ocrResult.Read.Blocks.Count > 0)
                        {
                            // All the scanned text is currently returned in a single block
                            foreach (var line in ocrResult.Read.Blocks[0].Lines)
                            {
                                textResult += " " + line.Text;
                            }
                        }
                        else
                        {
                            throw new ArgumentException("The OCR result did not contain any text");
                        }
                    }
                    break;

                case "application/pdf":
                    using (Stream stream = document.OpenReadStream())
                    {
                        using var pdf = new PdfDocument(new PdfReader(stream));
                        ITextExtractionStrategy strat = new LocationTextExtractionStrategy();

                        for (int i = 1; i <= pdf.GetNumberOfPages(); i++)
                        {
                            textResult += PdfTextExtractor.GetTextFromPage(pdf.GetPage(i), strat);
                        }
                    }
                    break;

                // Handles .doc and .docx word documents
                case "application/msword" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document":
                    using (Stream stream = document.OpenReadStream())
                    {
                        var doc = new Aspose.Words.Document(stream);
                        string text = doc.ToString(SaveFormat.Text);
                        
                        // TODO: Maybe find a better way to extract the text and maybe we need to add more replaces here
                        // Remove "Newline", "Carriage return", "Tab" and "Backspace" from the text 
                        textResult += text.Replace("\r\n", " ").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Replace("\b", " ");
                    }
                    break;

                case "text/plain":
                    using (Stream stream = document.OpenReadStream())
                    {
                        using var reader = new StreamReader(stream);
                        while (!reader.EndOfStream)
                        {
                            textResult += reader.ReadLine();
                        }
                    }
                    break;

                default:
                    throw new UnsupportedDocumentException("The document type provided for text extraction is not supported");
            }
            return (textResult, isTextDocument);
        }

        public async Task<Stream> GeneratePDF(Stream documentStream, string contentType)
        {

            switch (contentType.ToLower())
            {
                case "image/png" or "image/jpeg":

                    ImageAnalysisResult? ocrResult;

                    ocrResult = await _imageAnalysisService.PerformOCR(documentStream);

                    if (ocrResult.Read.Blocks.Count <= 0)
                    {
                        throw new ArgumentException("The OCR result did not contain any text");
                    }

                    // Find the DPI from the image  
                    double? verticalDPI;
                    double? horizontalDPI;

                    // Set the stream position to the beginning of the stream
                    documentStream.Position = 0;

                    using (SixLabors.ImageSharp.Image image = SixLabors.ImageSharp.Image.Load(documentStream))
                    {
                        if (image.Metadata.ResolutionUnits == SixLabors.ImageSharp.Metadata.PixelResolutionUnit.PixelsPerMeter)
                        {
                            // Convert the resolution in pixels per meter to DPI
                            verticalDPI = image.Metadata.VerticalResolution / 39.37;
                            horizontalDPI = image.Metadata.HorizontalResolution / 39.37;
                        }
                        else if (image.Metadata.ResolutionUnits == SixLabors.ImageSharp.Metadata.PixelResolutionUnit.PixelsPerCentimeter)
                        {
                            // Convert the resolution in pixels per centimeters to DPI
                            verticalDPI = image.Metadata.VerticalResolution * 2.54;
                            horizontalDPI = image.Metadata.HorizontalResolution * 2.54;
                        }
                        else if (image.Metadata.ResolutionUnits == SixLabors.ImageSharp.Metadata.PixelResolutionUnit.AspectRatio)
                        {
                            // In this case we dont know the DPI of the image, we therefore set a default DPI as a best effort
                            // We dont care about aspect ratio as we use the height and width of the image to create the PDF size
                            verticalDPI = 300;
                            horizontalDPI = 300;
                            _logger.LogWarning("[DocumentService] Used default DPI for image as we could not get the resolution of the image");
                        }
                        else
                        {
                            // In this case we should already have the resolution in DPI
                            verticalDPI = image.Metadata.VerticalResolution;
                            horizontalDPI = image.Metadata.HorizontalResolution;
                        }
                    }

                    // Manually close this stream as we dont need it anymore
                    documentStream.Close();

                    float height;
                    float width;

                    // Use the DPIs to calculate a height and width in points for the pdf
                    // First take height and width divided by DPIs to calculate size in inches,
                    // then multiply the size in inches by 72 to get size in points
                    if (verticalDPI == 0 || horizontalDPI == 0)
                    {
                        // If the metadata for the image has an invalid DPI, then we set DPI to a default of 300
                        height = ocrResult.Metadata.Height / 300f * 72;
                        width = ocrResult.Metadata.Width / 300f * 72;
                    }
                    else
                    {
                        height = ocrResult.Metadata.Height / (float)verticalDPI * 72;
                        width = ocrResult.Metadata.Width / (float)horizontalDPI * 72;
                    }

                    // Generate a PDF document stream with a canvas to place text on. The PDF has the same format as the scanned image
                    var pdfStream = new MemoryStream();

                    var writer = new PdfWriter(pdfStream);
                    var pdf = new PdfDocument(writer);
                    var page = pdf.AddNewPage(new PageSize(width, height));
                    var canvas = new Canvas(page, page.GetPageSize());

                    // All the scanned text is currently returned in a single block
                    var textBlock = ocrResult.Read.Blocks[0];

                    // Loop through all the textlines 
                    for (int i = 0; i < textBlock.Lines.Count; i++)
                    {
                        float averageBot = (float)(textBlock.Lines[i].BoundingPolygon[2].Y + textBlock.Lines[i].BoundingPolygon[3].Y) / 2;
                        float averageTop = (float)(textBlock.Lines[i].BoundingPolygon[0].Y + textBlock.Lines[i].BoundingPolygon[1].Y) / 2;

                        // TODO: Sometimes the font size varies small amounts between text that should be the same size
                        // Calculate the height in points of the boundinpolygon by dividing height in pixels by vertical DPI, then multiplying it by 72
                        // The boundingpolygon height seems to have some padding, so we divide it by 1.5 to get an appropriate font size
                        iText.Layout.Element.Paragraph paragraph = new iText.Layout.Element.Paragraph().SetFontSize((averageBot - averageTop) / (float)verticalDPI * 48);

                        foreach (var word in textBlock.Lines[i].Words)
                        {
                            if (word.Confidence > 0.8)
                            {
                                paragraph.Add($"{word.Text} ");
                            }
                            // Use "*" to warn about low confidence of a word
                            else if (word.Confidence > 0.5)
                            {
                                paragraph.Add($"{word.Text}(*) ");
                            }
                            else
                            {
                                paragraph.Add($"{word.Text}(**) ");
                            }
                        }
                        // Add the textline at the same position in the PDF as it was in the image. Convert y-coordinates from image grid to PDF grid,
                        // since image has (0,0) at top left corner while PDF has (0,0) at bottom left corner. Also convert coordinates to points
                        canvas.Add(paragraph.SetFixedPosition(textBlock.Lines[i].BoundingPolygon[3].X /
                            (float)horizontalDPI * 72, height - textBlock.Lines[i].BoundingPolygon[3].Y /
                            (float)verticalDPI * 72, width));
                    }

                    // Close all used resources to make sure that the PDF is created correctly
                    canvas.Close();
                    pdf.Close();
                    writer.Close();

                    // Need to create a new stream as the previous one was closed when closing the resources
                    return new MemoryStream(pdfStream.ToArray());

                // Converts .doc and .docx word documents
                case "application/msword" or "application/vnd.openxmlformats-officedocument.wordprocessingml.document":

                    // Create a word document from the stream
                    var wordDocument = new Aspose.Words.Document(documentStream);

                    documentStream.Close();

                    var wordToPdfStream = new MemoryStream();

                    // Save the word document as PDF to a new stream
                    wordDocument.Save(wordToPdfStream, SaveFormat.Pdf);

                    wordToPdfStream.Position = 0;

                    return wordToPdfStream;

                case "text/plain":

                    var plainTextToPdfStream = new MemoryStream();

                    // Create a PDF document
                    var plainTextPdfwriter = new PdfWriter(plainTextToPdfStream);
                    var plainTextPdf = new PdfDocument(plainTextPdfwriter);
                    var plainTextPdfDocument = new iText.Layout.Document(plainTextPdf);

                    // Extract all the text from the plain text document
                    string text;
                    using (var reader = new StreamReader(documentStream))
                    {
                        text = reader.ReadToEnd();
                    }

                    documentStream.Close();

                    plainTextPdfDocument.Add(new iText.Layout.Element.Paragraph(text)); 
                    
                    // This will close the writer and PdfDocument aswell
                    plainTextPdfDocument.Close();

                    // Need to create a new stream as the previous one was closed when closing the document
                    return new MemoryStream(plainTextToPdfStream.ToArray());

                default:
                    throw new UnsupportedDocumentException("The document type provided for PDF generation is not supported");
            }
        }

        public void ReadStopWords(string file)
        {
            // Unordered list of unique words.
            _stopWordSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                string[] stopWordsArray = File.ReadAllLines(file);
                // Use UnionWith to make the addition in bulk and not one by one.
                _stopWordSet.UnionWith(stopWordsArray);
            }
            catch (Exception e)
            {
                _logger.LogError("[StopWordFiltering] Error reading text file: {file}. Error message: {Message}", file, e.Message);
            }
        }

        public string FilterStopWords(string inputText)
        {
            if (_stopWordSet == null)
            {
                _logger.LogWarning("[StopWordFiltering] The HashSet containing the stop words is null.");
                return inputText;
            }
            // Split the input string into words 
            string[] words = inputText.Split(new[] { ' ', '\t', '\n', '\r', '.', ',', ';', ':', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);

            var filteredWords = new List<string>();
            foreach (string word in words)
            {
                if (_stopWordSet != null && !_stopWordSet.Contains(word.ToLower())) // Make the method case insensitive
                {
                    filteredWords.Add(word);
                }
            }

            // Append the words back into a string and return it
            return string.Join(" ", filteredWords);
        }
    }
}
