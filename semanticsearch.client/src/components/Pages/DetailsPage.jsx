import React, { useState, useEffect } from 'react';
import { getDocument } from '@api';
import { useNavigate } from 'react-router-dom';
import PreviewContent from '@modules/PreviewContent';
import { useMsal } from "@azure/msal-react";
import DetailsTable from '@modules/DetailsTable';
import VersionsViewer from '@modules/VersionsViewer';

const DetailsPage = () => {
    const navigate = useNavigate();
    const id = new URLSearchParams(location.search).get('id');
    const [errorMessage, setErrorMessage] = useState('');
    const [documentData, setDocumentData] = useState('');
    const [versionEnable, setVersionEnable] = useState(false);
    const [title, setTitle] = useState('');
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                if (inProgress === "none") { // Check here whether a change to the msal instance is in progress
                    const data = await getDocument(id, accounts, instance);
                    setDocumentData(data);
                    localStorage.setItem('documentData', JSON.stringify(data));
                    setTitle(data.documentProperties.title)
                }
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`This Document does not exist: ${error}`);
            }
        };

        // Fetch document data only if not available
        fetchDocument();
    }, [id, inProgress, accounts, instance]); // Include accounts and instance in the dependency array

    const handleEditClick = () => {
        navigate(`/Edit?id=${encodeURIComponent(id)}`);
    };

    const ViewPreviousDocumentVersion = () => {
        navigate(`/Details?id=${encodeURIComponent(documentData.documentProperties.previousVersionId)}`);
    };

    const ViewNextDocumentVersion = () => {
        navigate(`/Details?id=${encodeURIComponent(documentData.documentProperties.nextVersionId)}`);
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {documentData && (
                <React.Fragment>
                    <h1>{title}</h1>
                    <PreviewContent
                        id={id}
                        title={title}
                    />
                    <br />
                    <DetailsTable documentData={documentData} />
                    <button className="btn btn-warning" onClick={handleEditClick}>Edit</button>
                </React.Fragment>
            )}
            {documentData?.documentProperties?.previousVersionId && (
                <button onClick={ViewPreviousDocumentVersion}>
                    See Previous Version
                </button>
            )}

            {documentData?.documentProperties?.versionId && (
                <button onClick={() => setVersionEnable(true)}>
                    See All Versions
                </button>
            )}

            {documentData?.documentProperties?.nextVersionId && (
                <button onClick={ViewNextDocumentVersion}>
                    See Newer Version
                </button>
            )}
            {versionEnable &&
                <VersionsViewer
                    enabled={versionEnable}
                    versionId={documentData.documentProperties.versionId}
                    handleCancel={() => setVersionEnable(false)}
                />   
            }
        </div>
    );
};

export default DetailsPage;
