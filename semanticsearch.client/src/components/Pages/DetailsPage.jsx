import React, { useState, useEffect } from 'react';
import { getDocument } from '@api';
import { useParams, useNavigate } from 'react-router-dom';
import PreviewContent from '@modules/PreviewContent';
import { useMsal } from "@azure/msal-react";
import DetailsTable from '@modules/DetailsTable';

const DetailsPage = () => {
    const navigate = useNavigate();
    const id = new URLSearchParams(location.search).get('id');
    const [errorMessage, setErrorMessage] = useState('');
    const [documentData, setDocumentData] = useState('');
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
                };
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
            }
        };

        // Fetch document data only if not available
        if (!documentData) {
            fetchDocument();
        } else {
            setTitle(documentData.documentProperties.title);
        }
    }, [id, documentData, setDocumentData]);

    const handleEditClick = () => {
        navigate(`/Edit?id=${encodeURIComponent(id)}`);
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            {documentData && <h1>{title}</h1>}
            {documentData && <PreviewContent
                id={id}
                title={title}
            />}
            <br />

            {documentData && <DetailsTable documentData={documentData} />}
            <button className="btn btn-warning" onClick={handleEditClick}>Edit</button>
        </div>
    );
};

export default DetailsPage;
