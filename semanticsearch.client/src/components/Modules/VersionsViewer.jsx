import { useState, useEffect, useRef } from 'react';
import PropTypes from 'prop-types';
import { versionSearch } from '@api';
import SearchResultCard from '@modules/SearchResultCard';
import { useMsal } from "@azure/msal-react";
import loadingGif from '../../assets/loading.gif';

const VersionViewer = ({ enabled, versionId, handleCancel }) => {
    const [versionData, setVersionData] = useState([]);
    const [errorMessage, setErrorMessage] = useState('');
    const id = new URLSearchParams(window.location.search).get('id');
    const { accounts, instance, inProgress } = useMsal();
    const isFirstRender = useRef(true);
    const prevId = useRef(id);
    const [loading, setLoading] = useState(false);

    useEffect(() => {
        const handleVersions = async () => {
            try {
                if (inProgress === "none") {
                    setLoading(true);
                    const data = await versionSearch(versionId, accounts, instance);
                    setVersionData(data.documentList);
                    setLoading(false);
                }
            } catch (error) {
                setLoading(false);
                console.error('Error Finding Versions:', error.message);
                setErrorMessage(`Failed to Find Versions: ${error.message}`);
            }
        };
        if (enabled) {
            console.log("handling Version");
            handleVersions();
        }
    }, [enabled, inProgress, accounts, instance, versionId]);

    useEffect(() => {
        if (isFirstRender.current) {
            isFirstRender.current = false;
        } else if (enabled && prevId.current !== id) {
            handleCancel();
        }
        prevId.current = id;
    }, [id, enabled, handleCancel]);

    return (
        <div className="delete-card-overlay" onClick={handleCancel}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <div className="delete-card-modal" onClick={(e) => e.stopPropagation()}>
                <div className="delete-card-modal-content" style={{ maxHeight: '70vh', overflowY: 'auto' }}>
                    <h2>Versions</h2>
                    {loading && (
                        <div>
                            <img src={loadingGif} alt="Loading..." style={{ height: '100px', width: '100px' }} />
                        </div>
                    )}
                    <div className="delete-card-modal-buttons" style={{ maxWidth: '95%', }}>
                        <div onClick={(e) => e.stopPropagation()}>
                            {versionData.map((result, index) => (
                                <SearchResultCard key={index} result={result} />
                            ))}
                        </div>
                    </div>
                </div>
                <br />
                <button className="btn btn-secondary" onClick={(e) => {
                    e.stopPropagation();
                    handleCancel();
                }}>Close</button>
            </div>
        </div>
    );
};

VersionViewer.propTypes = {
    enabled: PropTypes.bool.isRequired,
    versionId: PropTypes.string.isRequired,
    handleCancel: PropTypes.func.isRequired,
};

export default VersionViewer;
