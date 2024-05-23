import { useState } from 'react';
import { uploadDocument } from '@api';
import PropertySelection from '@modules/PropertySelection';
import { useNavigate } from 'react-router-dom';
import { useMsal } from "@azure/msal-react";

const UploadPage = () => {
    const [selectedFile, setSelectedFile] = useState(null);
    const [previewImage, setPreviewImage] = useState(null);
    const [previewText, setPreviewText] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');
    const [title, setTitle] = useState('');
    const [uploadMessage, setUploadMessage] = useState('');
    const [edges, setEdges] = useState([]);
    const navigate = useNavigate();
    const { accounts, instance } = useMsal();

    const handleFileChange = (event) => {
        const file = event.target.files[0];
        setErrorMessage('');
        setPreviewImage(null);
        setPreviewText(null);

        // Check if the file type is supported (image or text)
        if (file.type.startsWith('image/')) {
            handleImageFile(file);
        } else if (file.type.startsWith('text/')) {
            handleTextFile(file);

        } else if (file.type.startsWith('application/msword')) {
            handleOtherFile(file)
        } else if (file.type.startsWith('application/vnd.openxmlformats-officedocument.wordprocessingml.document')) {
            handleOtherFile(file)
        } else {
            setErrorMessage('Unsupported file type.');
        }
    };

    const handleImageFile = (file) => {
        const img = new Image();
        img.onload = function () {
            // Check image dimensions
            const width = this.width;
            const height = this.height;
            const minSize = 50;
            const maxSize = 16000;

            if (width < minSize || height < minSize) {
                setErrorMessage('Image is too small (50x50 pixels or more).');
                return;
            }

            if (width > maxSize || height > maxSize) {
                setErrorMessage('Image is too large (16000x16000 pixels or less).');
                return;
            }

            // If image dimensions are within the range, proceed with file handling
            setSelectedFile(file);

            const reader = new FileReader();
            reader.onloadend = () => {
                setPreviewImage(reader.result);
            };
            reader.readAsDataURL(file);
            setTitle(file.name);
        };

        // Load the file into the image element
        img.src = URL.createObjectURL(file);
    };

    const handleTextFile = (file) => {
        const reader = new FileReader();
        setSelectedFile(file);
        reader.onloadend = () => {
            setPreviewText(reader.result);
        };
        reader.readAsText(file);
        setTitle(file.name);
    };

    const handleOtherFile = (file) => {
        setSelectedFile(file)
        setPreviewText("There is no Preview for this document type, you may still upload it.");
        setTitle(file.name);
    }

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

            const response = await uploadDocument(accounts, instance, selectedFile, title, edges);
            console.log('Upload response:', response);

            // Update upload message
            setUploadMessage(`Upload completed. UUID: ${response}, forwarding to details in 3 seconds`);
            // Reset state after successful upload
            setSelectedFile(null);
            setPreviewImage(null);
            setTitle('');
            setEdges([]);
            setErrorMessage('');
            setTimeout(() => {
                navigate(`/Details?id=${encodeURIComponent(response)}`);
            }, 3000);
        } catch (error) {
            console.error('Error uploading document:', error);
            setErrorMessage(`Error uploading document: ${error.message}`);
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
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            <h2>Upload:</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {uploadMessage && <p style={{ color: 'green' }}>{uploadMessage}</p>}
            {previewImage && (
                <div>
                    <h3>Preview:</h3>
                    <img src={previewImage} alt="Preview" style={{ maxWidth: '100%', maxHeight: '200px' }} />
                </div>
            )}
            {previewText && (
                <div>
                    <h3>Preview:</h3>
                    <p alt="Preview">{previewText}</p>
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
