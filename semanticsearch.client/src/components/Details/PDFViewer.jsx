import React from 'react';

//Styling here needs to be done outside in a different css document at some point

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
