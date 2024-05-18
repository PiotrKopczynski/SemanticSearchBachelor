import React, { useState, useEffect } from 'react';
import { versionSearch } from '@api';
import { useParams, useNavigate } from 'react-router-dom';
import SearchResultCard from '@modules/SearchResultCard';
import { useMsal } from "@azure/msal-react";

const VersionViewer = ({ enabled, versionId, handleCancel }) => {
    const navigate = useNavigate();
    const [versionData, setVersionData] = useState([]);
    const [errorMessage, setErrorMessage] = useState('');
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        const handleVersions = async () => {
            try {
                if (inProgress === "none") {
                    const data = await versionSearch(versionId, accounts, instance);
                    setVersionData(data.documentList);
                };
            } catch (error) {
                console.error('Error Finding Versions:', error.mesage);
                setErrorMessage(`Failed to Find Versions: ${error.message}`);
            }
        };
        if (enabled) {
            console.log("handling Version")
            handleVersions(); // Call handleVersions if the module is enabled
        }
    }, [enabled, inProgress]); // Dependency array with enabled and versionId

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

export default VersionViewer;