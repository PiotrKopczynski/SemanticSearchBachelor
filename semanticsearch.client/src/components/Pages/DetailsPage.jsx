import React, { useState, useEffect } from 'react';
import { getDocument, getDocumentFile, deleteDocument, generatePDF } from '@api';
import DeleteCard from '@modules/DeleteCard';
import { useParams, useNavigate } from 'react-router-dom';
import DownloadButton from '@modules/DownloadButton';

const DetailsPage = () => {
    const navigate = useNavigate();
    const [documentData, setDocumentData] = useState(null);
    const [fileSrcs, setfileSrcs] = useState(null);
    const [contentType, setContentType] = useState(null);
    const id = new URLSearchParams(location.search).get('id');
    const [errorMessage, setErrorMessage] = useState('');
    const [previewContent, setPreviewContent] = useState('');
    const [previewImage, setPreviewImage] = useState(null);
    const [showDeleteModal, setShowDeleteModal] = useState(false);

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                const data = await getDocument(id);
                setDocumentData(data);
                if (data) {
                    try {
                        // Fetch the document file data using getDocumentFile function
                        const { blob, contentType } = await getDocumentFile(id);
                        setfileSrcs(blob);
                        setContentType(contentType);
                        console.log("hii", fileSrcs);
                        // Check if it's a text document based on the content type
                        if (data.documentProperties.isTextDocument === 'True') {
                            // If it's a text document, set the preview content
                            const textContent = await blob.text();
                            setPreviewContent(textContent);
                        } else {
                            // If it's not a text document, set the preview image
                            const url = URL.createObjectURL(blob);
                            setPreviewImage(url);
                        }
                    } catch (error) {
                        console.error('Error fetching document file:', error);
                        setErrorMessage(`Failed to fetch document file: ${error.message}`);
                    }
                }
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
            }
        };

        fetchDocument();
    }, [id]);

    const handlePDFButtonClick = async () => {
        try {


            // Navigate to the PDF page for the specified id.
            navigate(`/PDFPage?id=${encodeURIComponent(id)}&title=${encodeURIComponent(documentData.documentProperties.title)}`);
        } catch (error) {
            console.error("Error:", error);
            setErrorMessage(`Failed to Generate PDF from document with id '${id}': ${error.message}`);
        }
    };


    const handleDelete = async () => {
        try {
            const response = await deleteDocument(id);
            if (response.status === 200) {
                setTimeout(() => {
                    navigate("/");
                }, 3000);
            } else {
                console.error('Error deleting document:', response.status);
                setErrorMessage('Error deleting document:', response.status);
                setShowDeleteModal(false);
            }
        } catch (error) {
            console.error('Error deleting document:', error);
            setErrorMessage(`Failed to Delete document with id '${id}': ${error.message}`);
            setShowDeleteModal(false);
        }
    };

    const renderTableRows = (documentData) => {
        return Object.entries(documentData).map(([key, value]) => (
            <tr key={key}>
                <td>{key}</td>
                <td>{renderValue(value)}</td>
            </tr>
        ));
    };

    const renderValue = (value) => {
        if (Array.isArray(value)) {
            return value.join(', ');
        } else if (typeof value === 'object') {
            return Object.entries(value).map(([k, v]) => (
                <div key={k}>
                    <strong>{k}:</strong> {Array.isArray(v) ? v.join(', ') : v}
                </div>
            ));
        } else {
            return value;
        }
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {documentData && <h1>{documentData.documentProperties.title}</h1>}

            <div>
                <h3>Preview:</h3>
                {previewContent && <pre>{previewContent}</pre>}
                {previewImage && (
                    <>
                        <img src={previewImage} alt="Preview" style={{ maxWidth: '100%', border: '1px solid black' }} />
                    </>
                )}
                <div style={{ display: 'flex', gap: '8px', paddingTop: '4px' }}>
                    <button type="button" class="btn btn-secondary" onClick={handlePDFButtonClick}>View PDF</button>
                    <DownloadButton data={fileSrcs} mimeType={contentType} filename={documentData && documentData.documentProperties.title || "document"} />
                </div>
            </div>

            <br />

            <table className="details-table">
                <tbody>
                    {documentData &&
                        Object.entries(documentData).map(([section, data]) => (
                            <React.Fragment key={section}>
                                <tr>
                                    <th colSpan="2">{section}</th>
                                </tr>
                                {renderTableRows(data)}
                            </React.Fragment>
                        ))}
                </tbody>
            </table>
            <button className="btn btn-danger" onClick={() => setShowDeleteModal(true)}>Delete</button>

            {showDeleteModal && (
                <DeleteCard
                    onCancel={() => setShowDeleteModal(false)}
                    onConfirm={handleDelete}
                />
            )}
        </div>
    );
};

export default DetailsPage;
