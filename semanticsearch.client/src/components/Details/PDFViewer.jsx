import React from 'react';

const PDFViewer = ({ pdfUrl }) => {
    return (
        <div style={{ width: '100%', height: '100vh' }}>
            <iframe
                src={pdfUrl}
                title="PDF Viewer"
                width="100%"
                height="100%"
                frameBorder="0"
            />
        </div>
    );
};

export default PDFViewer;
