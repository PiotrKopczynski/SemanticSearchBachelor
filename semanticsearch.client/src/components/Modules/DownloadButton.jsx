import { useState } from 'react';
import PropTypes from 'prop-types';

const DownloadButton = ({ data, mimeType, filename }) => {
    const [errorMessage, setErrorMessage] = useState('');

    const getFileExtension = (mimeType) => {
        try {
            switch (mimeType) {
                case 'application/pdf':
                    return '.pdf';
                case 'text/plain':
                    return '.txt';
                case 'image/jpeg':
                    return '.jpg';
                case 'image/png':
                    return '.png';
                case 'application/msword':
                    return '.doc';
                case 'application/vnd.openxmlformats-officedocument.wordprocessingml.document':
                    return '.docx';
                case 'application/octet-stream':
                    return ".octet-stream";
                default:
                    return '';
            }
        } catch (error) {
            // Handle errors
            console.error("Error:", error);
            setErrorMessage(`Failed to Determine fileType (${mimeType}):  ${error.message}`);
        }
    };

    const handleDownload = () => {
        try {
            // Determine file extension
            const fileExtension = getFileExtension(mimeType);

            // Append file extension to filename
            const fileNameWithExtension = filename + fileExtension;

            // Create a temporary URL for the Blob
            const url = URL.createObjectURL(data);

            // Create an anchor element to trigger the download
            const a = document.createElement('a');
            a.href = url;
            a.download = fileNameWithExtension;

            // Append the anchor to the body and trigger the click event
            document.body.appendChild(a);
            a.click();

            // Clean up by removing the anchor and revoking the URL
            document.body.removeChild(a);
            URL.revokeObjectURL(url);
        } catch (error) {
            // Handle errors
            console.error("Error:", error);
            setErrorMessage(`Failed to download file (${data}):  ${error.message}`);
            alert(`Failed to download file: ${error.message}`);
        }
    };

    return (
        <div>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <button type="button" className="btn btn-light" onClick={handleDownload}>Download {filename} as {getFileExtension(mimeType)}</button>
        </div>
    );
};

// Prop Types validation
DownloadButton.propTypes = {
    data: PropTypes.instanceOf(Blob).isRequired,
    mimeType: PropTypes.string.isRequired,
    filename: PropTypes.string.isRequired
};

export default DownloadButton;