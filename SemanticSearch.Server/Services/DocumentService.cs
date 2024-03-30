using Aspose.Words;
using Azure.AI.Vision.ImageAnalysis;
using iText.Kernel.Exceptions;
using iText.Kernel.Geom;
using iText.Kernel.Pdf;
using iText.Kernel.Pdf.Canvas.Parser;
using iText.Kernel.Pdf.Canvas.Parser.Listener;
using iText.Layout;
using SemanticSearch.Server.CustomExceptions;
using System.ComponentModel;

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

        public async Task<(string, bool)> textFromDocument(IFormFile document)
        {
            string textResult = string.Empty;
            bool isTextDocument = true;

            // Extract text based on the document type
            switch (document.ContentType.ToLower())
            {
                case "image/png" or "image/jpeg":
                    try
                    {
                        isTextDocument = false;
                        // Create a read stream from the file
                        using Stream stream = document.OpenReadStream();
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
                            _logger.LogError("[DocumentService] In textFromDoucment(), the OCR result did not contain any text");
                        }
                    }
                    // Exceptions have been handled individually in performOCR already
                    catch (Exception) 
                    {
                        _logger.LogError("[DocumentService] Exception: In textFromDoucment(), failed to perform OCR on the document");
                        throw;
                    }
                        break;

                case "application/pdf":
                    try
                    {
                        using Stream stream = document.OpenReadStream();
                        using var pdf = new PdfDocument(new PdfReader(stream));
                        var strat = new LocationTextExtractionStrategy();

                        for (int i = 0; i < pdf.GetNumberOfPages(); i++)
                        {
                            textResult += PdfTextExtractor.GetTextFromPage(pdf.GetPage(i), strat);
                        }
                    }
                    catch (PdfException e)
                    {
                        _logger.LogError("[DocumentService] There is something wrong with the PDF provided for text extraction: {e}", e.Message);
                        throw;
                    }
                    catch (NotSupportedException e)
                    {
                        _logger.LogError("[DocumentService] The PDF file provided to textFromDocument() is not supported by 'OpenReadStream': {e}", e.Message);
                        throw;
                    }
                    catch (FileNotFoundException e)
                    {
                        _logger.LogError("[DocumentService] Failed to find the PDF file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (IOException e)
                    {
                        _logger.LogError("[DocumentService] Something went wrong when trying to read the PDF file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (Exception e)
                    {
                        _logger.LogError("[DocumentService] Unkown failure when trying to extract text from a PDF document: {e}", e.Message);
                        throw;
                    }
                    break;

                // Handles .doc and .docx word documents
                case "application/msword" or "application /vnd.openxmlformats-officedocument.wordprocessingml.document":
                    try
                    {
                        using Stream stream = document.OpenReadStream();
                        var doc = new Aspose.Words.Document(stream);
                        textResult += doc.ToString(SaveFormat.Text);
                    }
                    catch (UnsupportedFileFormatException e)
                    {
                        _logger.LogError("[DocumentService] The MS Word file provided to textFromDocument() does not have the correct format: {e}", e.Message);
                        throw;
                    }
                    catch (LicenseException e)
                    {
                        _logger.LogError("[DocumentService] The provdided license for Aspose is not valid: {e}", e.Message);
                        throw;
                    }
                    catch (NotSupportedException e)
                    {
                        _logger.LogError("[DocumentService] The MS Word file provided to textFromDocument() is not supported by 'OpenReadStream': {e}", e.Message);
                        throw;
                    }
                    catch (FileNotFoundException e)
                    {
                        _logger.LogError("[DocumentService] Failed to find the MS Word file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (IOException e)
                    {
                        _logger.LogError("[DocumentService] Something went wrong when trying to read the MS Word file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (Exception e)
                    {
                        _logger.LogError("[DocumentService] Unkown failure when trying to extract text from a MS Word document: {e}", e.Message);
                        throw;
                    }
                    break;

                case "text/plain":
                    try
                    {
                        using Stream stream = document.OpenReadStream();
                        using var reader = new StreamReader(stream);
                        while (!reader.EndOfStream)
                        {
                            textResult += reader.ReadLine();
                        }
                    }
                    catch (ArgumentException e)
                    {
                        _logger.LogError("[DocumentService] In textFromDocument(), the stream from the plain text document is not valid for StreamReader: {e}", e.Message);
                        throw;
                    }
                    catch (FileNotFoundException e)
                    {
                        _logger.LogError("[DocumentService] Failed to find the plain text file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (IOException e)
                    {
                        _logger.LogError("[DocumentService] Something went wrong when trying to read the plain text file to extract text from: {e}", e.Message);
                        throw;
                    }
                    catch (Exception e)
                    {
                        _logger.LogError("[DocumentService] In textFromDoucment(), failed to read the plain text document: {e}", e.Message);
                        throw;
                    }
                    break;

                default:
                    _logger.LogError("[DocumentService] The document type provided for textFromDocument() is not supported");
                    throw new UnsupportedDocumentException("The document type provided for text extraction is not supported");
        }
            return (textResult, isTextDocument);
        }

        public async Task<Stream> generatePDF(Stream documentStream)
        {
            ImageAnalysisResult? ocrResult;

            try
            {
                ocrResult = await _imageAnalysisService.PerformOCR(documentStream);
            }
            // Exceptions have been handled individually in performOCR already
            catch (Exception)
            {
                _logger.LogError("[DocumentService] Exception: In generatePdf(), failed to perform OCR on the document");
                throw;
            }

            if (ocrResult.Read.Blocks.Count <= 0)
            {
                _logger.LogError("[DocumentService] The OCR result did not contain any text");
                throw new ArgumentException("The OCR result did not contain any text");
            }
  
            // Find the DPI from the image  
            double? verticalDPI;
            double? horizontalDPI;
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
            using (MemoryStream pdfStream = new MemoryStream())
            {
                var writer = new PdfWriter(pdfStream);
                var pdf = new PdfDocument(writer);
                var page = pdf.AddNewPage(new PageSize(width, height));
                var document = new iText.Layout.Document(pdf);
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

                canvas.Close();
                document.Close();

                pdfStream.Position = 0; 

                return pdfStream; 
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
