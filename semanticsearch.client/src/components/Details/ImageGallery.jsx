import React from 'react';

//Styling here needs to be done outside in a different css document at some point

const ImageGallery = ({ images }) => {
    return (
        <div>
            <h3>Image Gallery</h3>
            <div style={{ display: 'flex', flexWrap: 'wrap' }}>
                {images.map((image, index) => (
                    <img key={index} src={image} alt={`Image ${index + 1}`} style={{ imageRendering: 'pixelated', width: '200px', margin: '5px' }} />
                ))}
            </div>
        </div>
    );
};

export default ImageGallery;
