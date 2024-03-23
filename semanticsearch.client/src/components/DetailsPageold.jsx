import React, { useState } from 'react';
import PDFViewer from './Details/PDFViewer';
import ObjectInfo from './Details/ObjectInfo';
import ImageGallery from './Details/ImageGallery';

const DetailsPageold = () => {
    const [activeButton, setActiveButton] = useState(null);
    const [content, setContent] = useState(null);

    // Sample post data (replace with actual data from your application)
    const post = {
        id: 1,
        title: 'Sample Post Title',
        author: 'John Doe',
        content: 'Lorem ipsum dolor sit amet, consectetur adipiscing elit. Nullam eget lectus eget velit bibendum condimentum. Sed pulvinar ultricies diam, ut lacinia ligula bibendum ut. Cras ut aliquam velit. Integer in purus nec turpis fringilla vehicula.',
        createdAt: 'January 31, 2024',
    };

    // Sample image URLs (replace with actual image URLs)
    const images = ['/src/assets/murkcool.png', '/src/assets/pachacool.png', '/src/assets/brightwingcool.webp'];

    const toggleContent = (contentType) => {
        setContent(contentType);
        setActiveButton(contentType);
    };

    return (
        <div style={{ alignItems: 'unset', justifyContent: 'unset', display: 'block' }}>
            <h1> Details for {post.title}</h1>
            <h2>{post.title}</h2>
            <p>Author: {post.author}</p>
            <p>Date: {post.createdAt}</p>
            <div>{post.content}</div>
            <div>
                <button style={{ backgroundColor: activeButton === 'info' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeButton === 'info' ? '#fff' : '#CCCCCC' }} onClick={() => toggleContent('info')}>
                    Show Info
                </button>
                <button style={{ backgroundColor: activeButton === 'gallery' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeButton === 'gallery' ? '#fff' : '#CCCCCC' }} onClick={() => toggleContent('gallery')}>
                    Show Gallery
                </button>
                <button style={{ backgroundColor: activeButton === 'pdf' ? '#1a1a1a' : 'rgba(0, 0, 0, 0.1)', color: activeButton === 'pdf' ? '#fff' : '#CCCCCC' }} onClick={() => toggleContent('pdf')}>
                    Show PDF
                </button>
            </div>
            {content === 'info' && <ObjectInfo info="Sample object information" />}
            {content === 'gallery' && <ImageGallery images={images} />}
            {content === 'pdf' && <PDFViewer pdfUrl="/src/assets/pdf.pdf" />}
        </div>
    );
};

export default DetailsPageold;
