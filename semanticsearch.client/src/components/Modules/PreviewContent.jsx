import { useState, useEffect } from 'react';
import PropTypes from 'prop-types';
import { getDocumentFile } from '@api';
import { useNavigate } from 'react-router-dom';
import DownloadButton from '@modules/DownloadButton';
import { useMsal } from "@azure/msal-react";

const PreviewContent = ({ id, title }) => {
    const navigate = useNavigate();
    const [fileSrcs, setFileSrcs] = useState(null);
    const [contentType, setContentType] = useState(null);
    const [errorMessage, setErrorMessage] = useState('');
    const [previewContent, setPreviewContent] = useState('');
    const [fullContent, setFullContent] = useState('');
    const [previewImage, setPreviewImage] = useState(null);
    const [isTruncated, setIsTruncated] = useState(false);
    const { accounts, instance } = useMsal();

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                // Fetch the document file data using getDocumentFile function
                const { blob, contentType } = await getDocumentFile(id, accounts, instance);
                setFileSrcs(blob);
                setContentType(contentType);

                // Check if it's a text document based on the content type
                if (contentType === 'text/plain') {
                    // If it's a text document, set the preview content
                    const textContent = await blob.text();
                    setFullContent(textContent);
                    const truncatedContent = truncateText(textContent, 20, 1000);
                    setPreviewContent(truncatedContent);
                    setIsTruncated(textContent !== truncatedContent);
                } else {
                    // If it's not a text document, set the preview image
                    const url = URL.createObjectURL(blob);
                    setPreviewImage(url);
                }
            } catch (error) {
                console.error('Error fetching document file:', error);
                setErrorMessage(`Failed to fetch document file: ${error.message}`);
            }
        };

        fetchDocument();
    }, [id, accounts, instance]);

    const handleShowMore = () => {
        if (isTruncated) {
            setPreviewContent(fullContent);
            setIsTruncated(false);
        } else {
            setPreviewContent(truncateText(fullContent, 20, 1000));
            setIsTruncated(true);
        }
    };

    const truncateText = (text, maxLines, maxWords) => {
        const lines = text.split('\n');
        if (lines.length > maxLines) {
            text = lines.slice(0, maxLines).join('\n');
        }

        const words = text.split(/\s+/);
        if (words.length > maxWords) {
            text = words.slice(0, maxWords).join(' ');
        }

        return text;
    };

    const handlePDFButtonClick = async () => {
        try {
            navigate(`/PDFPage?id=${encodeURIComponent(id)}&title=${encodeURIComponent(title)}`);
        } catch (error) {
            console.error("Error:", error);
            setErrorMessage(`Failed to Generate PDF from document with id '${id}': ${error.message}`);
        }
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}

            <div>
                <h3>Preview:</h3>
                {previewContent && (
                    <div>
                        <pre>{previewContent}</pre>
                        {isTruncated && <pre>...</pre>}
                        <button onClick={handleShowMore}>
                            Show {isTruncated ? "more" : "less"}
                        </button>
                    </div>
                )}
                {previewImage && (
                    <img src={previewImage} alt="Preview is missing" style={{ maxWidth: '100%', border: '1px solid black' }} />
                )}
                <div style={{ display: 'flex', gap: '8px', paddingTop: '4px' }}>
                    <button type="button" className="btn btn-secondary" onClick={handlePDFButtonClick}>
                        View PDF
                    </button>
                    {fileSrcs && contentType ? (
                        <DownloadButton data={fileSrcs} mimeType={contentType} filename={title} />
                    ) : (
                        <p>No download available</p>
                    )}
                </div>
            </div>
        </div>
    );
};

// Prop Types validation
PreviewContent.propTypes = {
    id: PropTypes.string.isRequired,
    title: PropTypes.string.isRequired,
};

export default PreviewContent;
