import React, { useState } from 'react';
import { UploadDocument } from '../../services/api';
import DocumentPropertyDropdown from './DocumentPropertyDropdown';

const UploadImage = () => {
    const [selectedFile, setSelectedFile] = useState(null);
    const [previewImage, setPreviewImage] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');
    const [metadata, setMetadata] = useState({
        documentProperties: {
            title: '',
            description: ''
        },
        documentEdges: {}
    });

    const handleFileChange = (event) => {
        const file = event.target.files[0];
        setSelectedFile(file);

        const reader = new FileReader();
        reader.onloadend = () => {
            setPreviewImage(reader.result);
        };
        reader.readAsDataURL(file);
    };

    const handleMetadataChange = (event) => {
        const { name, value } = event.target;
        setMetadata({
            ...metadata,
            documentProperties: {
                ...metadata.documentProperties,
                [name]: value
            }
        });
    };

    const handleUpload = async () => {
        try {
            setLoading(true);
            if (!selectedFile) {
                setErrorMessage('Please select a file to upload.');
                return;
            }

            const response = await UploadDocument(selectedFile, metadata);
            console.log('Upload response:', response);

            // Reset state after successful upload
            setSelectedFile(null);
            setPreviewImage(null);
            setMetadata({
                documentProperties: {
                    title: '',
                    description: ''
                },
                documentEdges: {}
            });
            setErrorMessage('');
        } catch (error) {
            console.error('Error uploading document:', error);
            setErrorMessage('Error uploading document. Please try again.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div>
            <h2>Upload Document</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {previewImage && (
                <div>
                    <h3>Preview:</h3>
                    <img src={previewImage} alt="Preview" style={{ maxWidth: '100%', maxHeight: '200px' }} />
                </div>
            )}
            <input type="file" accept=".pdf,.doc,.docx,.txt,.png,.jpg" onChange={handleFileChange} />
            <div>
                <label>Title:</label>
                <input type="text" name="title" value={metadata.documentProperties.title} onChange={handleMetadataChange} />
            </div>
            <div>
                <label>Description:</label>
                <textarea name="description" value={metadata.documentProperties.description} onChange={handleMetadataChange}></textarea>
            </div>
            <button onClick={handleUpload} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
            <DocumentPropertyDropdown></DocumentPropertyDropdown>
        </div>
    );
};

export default UploadImage;
