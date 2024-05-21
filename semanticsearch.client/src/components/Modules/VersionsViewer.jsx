import { useState, useEffect } from 'react';
import PropTypes from 'prop-types'; // Import PropTypes
import { versionSearch } from '@api';
import SearchResultCard from '@modules/SearchResultCard';
import { useMsal } from "@azure/msal-react";

const VersionViewer = ({ enabled, versionId, handleCancel }) => {
    const [versionData, setVersionData] = useState([]);
    const [errorMessage, setErrorMessage] = useState('');
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        const handleVersions = async () => {
            try {
                if (inProgress === "none") {
                    const data = await versionSearch(versionId, accounts, instance);
                    setVersionData(data.documentList);
                }
            } catch (error) {
                console.error('Error Finding Versions:', error.message); // Corrected typo: error.message
                setErrorMessage(`Failed to Find Versions: ${error.message}`);
            }
        };
        if (enabled) {
            console.log("handling Version")
            handleVersions(); // Call handleVersions if the module is enabled
        }
    }, [enabled, inProgress, accounts, instance, versionId]); // Include missing dependencies

    return (
        <div className="delete-card-overlay">
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <div className="delete-card-modal">
                <div className="delete-card-modal-content">
                    <h2>Versions</h2>
                    <div className="delete-card-modal-buttons">
                        <div>
                            {versionData.map((result, index) => (
                                <SearchResultCard key={index} result={result} />
                            ))}
                        </div>
                        {/* Button to cancel the window being enabled */}
                        <button className="btn btn-secondary" onClick={handleCancel}>Close</button>
                    </div>
                </div>
            </div>
        </div>
    );
};

// PropTypes validation for props
VersionViewer.propTypes = {
    enabled: PropTypes.bool.isRequired,
    versionId: PropTypes.string.isRequired,
    handleCancel: PropTypes.func.isRequired,
};

export default VersionViewer;
