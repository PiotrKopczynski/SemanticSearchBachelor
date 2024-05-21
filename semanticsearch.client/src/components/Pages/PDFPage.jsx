import React, { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import DownloadButton from '@modules/DownloadButton';
import { generatePDF } from '@api';
import { useMsal } from "@azure/msal-react";

//Styling here needs to be done outside in a different css document at some point

const PDFViewer = () => {
    const title = new URLSearchParams(location.search).get('title');
    const id = new URLSearchParams(location.search).get('id');
    const navigate = useNavigate();
    const [pdfData, setPDFData] = useState(null);
    const [pdfUrl, setPDFUrl] = useState(null);
    const [errorMessage, setErrorMessage] = useState('');
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        if (inProgress === "none") { // Check here whether a change to the msal instance is in progress
            const fetchPDF = async () => {
                try {
                    // Generate the PDF
                    const pdfBlob = await generatePDF(id, accounts, instance);
                    const url = URL.createObjectURL(pdfBlob);
                    setPDFData(pdfBlob);
                    setPDFUrl(url);
                } catch (error) {
                    console.error('Error fetching PDF:', error);
                    setErrorMessage(`Failed to get PDF: ${error.message}`);
                }
            };

            fetchPDF();
        }
    }, [id, inProgress, accounts, instance]);


    if (inProgress !== "none") {
        // The authentication process is in progress
        return <div>Loading...</div>;
    }

    const handleCancel = () => {
        console.log('Returning to Details');
        navigate(`/Details?id=${encodeURIComponent(id)}`);
    }

    return (
        <div>
            <br></br>
            <h1>{title}</h1>
            <br></br>
            <div style={{ width: '100%', height: '80vh' }}>
                {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
                {!pdfData ? (
                    <p>Loading PDF...</p>
                ) : (
                    <React.Fragment>
                        <iframe
                            src={pdfUrl}
                            title="PDF Viewer"
                            width="100%"
                            height="100%"
                        />
                        <div style={{ display: 'flex', gap: '8px' }}>
                            {pdfData && (
                                <DownloadButton data={pdfData} mimeType="application/pdf" filename={title} />
                            )}
                            <button type="button" className="btn btn-info" onClick={handleCancel}>
                                Return to Details
                            </button>
                        </div>
                    </React.Fragment>
                )}
            </div>
        </div>
    );
};

export default PDFViewer;