import React, { useState } from 'react';
import { addImage } from '../../services/api';

const UploadImage = () => {
    const [selectedImage, setSelectedImage] = useState(null);
    const [loading, setLoading] = useState(false);
    const [errorMessage, setErrorMessage] = useState('');

    const handleImageChange = (event) => {
        setSelectedImage(event.target.files[0]);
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
            <input type="file" accept="image/*" onChange={handleImageChange} />
            <button onClick={handleUpload} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
        </div>
    );
};

export default UploadImage;