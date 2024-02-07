import React, { useState } from 'react';
import { addImage } from '../../services/api';

const UploadImage = () => {
    const [selectedImage, setSelectedImage] = useState(null);
    const [previewImage, setPreviewImage] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');

    const handleImageChange = (event) => {
        const file = event.target.files[0];
        setSelectedImage(file);

        const reader = new FileReader();
        reader.onloadend = () => {
            setPreviewImage(reader.result);
        };
        reader.readAsDataURL(file);
    };

    const handleUpload = async () => {
        try {
            setLoading(true);
            if (!selectedImage) {
                setErrorMessage('Please select an image to upload.');
                return;
            }

            const formData = new FormData();
            formData.append('image', selectedImage);

            const response = await addImage(formData);
            console.log('Image upload response:', response);

            // Reset the state after successful upload
            setSelectedImage(null);
            setPreviewImage(null);
            setErrorMessage('');
        } catch (error) {
            console.error('Error uploading image:', error);
            setErrorMessage('Error uploading image. Please try again.');
        } finally {
            setLoading(false);
        }
    };

    return (
        <div>
            <h2>Upload Image</h2>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {previewImage && (
                <div>
                    <h3>Preview:</h3>
                    <img src={previewImage} alt="Preview" style={{ maxWidth: '100%', maxHeight: '200px' }} />
                </div>
            )}
            <input type="file" accept="image/*" onChange={handleImageChange} />
            <button onClick={handleUpload} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
        </div>
    );
};

export default UploadImage;