import React, { useState, useEffect } from 'react';
import { getDocument, getDocumentFile, deleteDocument, generatePDF } from '../services/api';
import DeleteCard from './Modules/DeleteCard';
import { useParams, useNavigate } from 'react-router-dom';

const DetailsPage = () => {
    const navigate = useNavigate();
    const [documentData, setDocumentData] = useState(null);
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
                    const fileSrc = await getDocumentFile(id); // Fetch file data
                    if (data.documentProperties.isTextDocument === 'True') {
                        // If it's a text document, set the preview content
                        const response = await fetch(fileSrc);
                        const textContent = await response.text();
                        setPreviewContent(textContent);
                    } else {
                        // If it's not a text document, set the preview image
                        setPreviewImage(fileSrc);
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

            // Generate the PDF
            const pdfBlob = await generatePDF(id);
            const blob = new Blob([pdfBlob], { type: 'application/pdf' });
            const url = URL.createObjectURL(blob);

            // Create an anchor element
            const a = document.createElement('a');
            a.href = url;
            a.download = 'document.pdf';

            // Append the anchor element to the body
            document.body.appendChild(a);
            a.click();

            // Remove the anchor element from the body
            document.body.removeChild(a);
            // Revoke the temporary URL to release browser resources
            URL.revokeObjectURL(url);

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
                        <img src={previewImage} alt="Preview" style={{ maxWidth: '100%' }} />
                        <button onClick={handlePDFButtonClick}>Get PDF</button>
                    </>
                )}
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
