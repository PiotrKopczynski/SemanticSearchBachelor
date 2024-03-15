import React, { useState } from 'react';
import { uploadDocument } from '../services/api';

const UploadPage = () => {
    const [selectedFile, setSelectedFile] = useState(null);
    const [previewImage, setPreviewImage] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');
    const [title, setTitle] = useState('');

    const handleFileChange = (event) => {
        const file = event.target.files[0];
        setSelectedFile(file);

        const reader = new FileReader();
        reader.onloadend = () => {
            setPreviewImage(reader.result);
        };
        reader.readAsDataURL(file);
    };


    const handleMetadataChange = (e) => {
        setTitle(e.target.value)
    };

    const handleUpload = async () => {
        try {
            setLoading(true);
            if (!selectedFile) {
                setErrorMessage('Please select a file to upload.');
                return;
            }

            const response = await uploadDocument(selectedFile, title);
            console.log('Upload response:', response);

            // Reset state after successful upload
            setSelectedFile(null);
            setPreviewImage(null);
            setTitle('');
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
            <h2>Upload:</h2>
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
                <input type="text" name="title" value={title} onChange={handleMetadataChange} />
            </div>
            <button onClick={handleUpload} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
        </div>
    );
};

export default UploadPage;
