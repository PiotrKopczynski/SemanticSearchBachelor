import React, { useState } from 'react';
import { uploadDocument } from '../services/api';
import PropertySelection from './Upload/PropertySelection';

const UploadPage = () => {
    const [selectedFile, setSelectedFile] = useState(null);
    const [previewImage, setPreviewImage] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');
    const [title, setTitle] = useState('');
    const [uploadMessage, setUploadMessage] = useState('');
    const [edges, setEdges] = useState([]);

    const handleFileChange = (event) => {
        const file = event.target.files[0];
        setSelectedFile(file);

        const reader = new FileReader();
        reader.onloadend = () => {
            setPreviewImage(reader.result);
        };
        reader.readAsDataURL(file);
        setTitle(file.name);
    };

    const handleMetadataChange = (e) => {
        setTitle(e.target.value);
    };

    const handleUpload = async () => {
        try {
            setLoading(true);
            if (!selectedFile) {
                setErrorMessage('Please select a file to upload.');
                return;
            }

            const response = await uploadDocument(selectedFile, title, edges);
            console.log('Upload response:', response);

            // Update upload message
            setUploadMessage(`Upload completed. UUID: ${response.uuid}`);

            // Reset state after successful upload
            setSelectedFile(null);
            setPreviewImage(null);
            setTitle('');
            setEdges([]);
            setErrorMessage('');
        } catch (error) {
            console.error('Error uploading document:', error);
            setErrorMessage('Error uploading document. Please try again.');
        } finally {
            setLoading(false);
        }
    };

    const handleAddProperty = () => {
        setEdges([...edges, { label: '', value: '' }]);
    };

    const handleRemoveProperty = (index) => {
        const newEdges = [...edges];
        newEdges.splice(index, 1);
        setEdges(newEdges);
    };

    const handlePropertyChange = (index, label, value) => {
        const newEdges = [...edges];
        newEdges[index] = { label, value };
        setEdges(newEdges);
    };

    return (
        <div>
            <h2>Upload:</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {uploadMessage && <p style={{ color: 'green' }}>{uploadMessage}</p>}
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
            <div>
                <h3>Properties:</h3>
                {edges.map((edge, index) => (
                    <div key={index}>
                        <PropertySelection
                            label={edge.label}
                            value={edge.value}
                            onChange={(label, value) => handlePropertyChange(index, label, value)}
                        />
                        <button onClick={() => handleRemoveProperty(index)}>Remove Property</button>
                    </div>
                ))}
                <button onClick={handleAddProperty}>Add Property</button>
            </div>
            <button onClick={handleUpload} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
        </div>
    );
};

export default UploadPage;
