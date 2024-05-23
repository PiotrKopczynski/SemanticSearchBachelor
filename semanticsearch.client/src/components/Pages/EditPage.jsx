import { useState, useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { getDocument, updateDocument } from '@api';
import DeleteCard from '@modules/DeleteCard';
import PreviewContent from '@modules/PreviewContent';
import PropertySelection from '@modules/PropertySelection';
import loadingGif from '../../assets/loading.gif';
import EditTable from '@modules/EditTable';
import { useMsal } from "@azure/msal-react";

const EditPage = () => {
    const navigate = useNavigate();
    const id = new URLSearchParams(location.search).get('id');
    const [ documentData, setDocumentData ] = useState(null);
    const [newFileData, setNewFileData] = useState(null);
    const [title, setTitle] = useState('');
    const [errorMessage, setErrorMessage] = useState('');
    const [showDeleteModal, setShowDeleteModal] = useState(false);
    const [newTitle, setNewTitle] = useState('');
    const [edges, setEdges] = useState([]);
    const [loading, setLoading] = useState(false);
    const { accounts, instance, inProgress } = useMsal();
    const shouldFetchDocument = useRef(true);

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                let data;
                const storedData = JSON.parse(localStorage.getItem('documentData'));
                if (storedData && storedData.documentProperties.id === id) {
                    data = storedData;
                } else {
                    data = await getDocument(id, accounts, instance);
                }
                setDocumentData(data);
                setTitle(data.documentProperties.title);
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`Failed to get document with id '${id}': ${error}`);
            }
        };

        if (shouldFetchDocument.current && inProgress === "none") {
            fetchDocument();
            shouldFetchDocument.current = false; // Set to false after initial fetch
        }
    }, [id, inProgress, accounts, instance]);

    const onTableDelete = async () => {
        try {
            fetchDataUntilChanged();
        } catch (error) {
            console.error('Error fetching document:', error);
            setErrorMessage(`Failed to get document with id '${id}': ${error}`);
        }
    };

    const fetchDataUntilChanged = async () => {
        try {
            setLoading(true);
            const newData = await getDocument(id, accounts, instance);
            if (JSON.stringify(newData) !== JSON.stringify(documentData)) {
                setDocumentData(newData);
                localStorage.setItem('documentData', JSON.stringify(newData));
                setLoading(false);
            } else {
                // If data hasn't changed, fetch again after 2 seconds
                setTimeout(fetchDataUntilChanged, 2000);
            }
        } catch (error) {
            console.error('Error fetching document:', error);
        }
    };

    const handleFileChange = (event) => {
        const file = event.target.files[0];
        setNewFileData(file);
    };

    const handleTitleChange = (e) => {
        setNewTitle(e.target.value);
    };

    const handleSubmit = async (e) => {
        e.preventDefault(); // Prevent default form submission behavior
        try {
            setLoading(true);
            // Call the function to update the document
            const response = await updateDocument(newTitle, newFileData, documentData, accounts, instance, edges);
            // Handle the response from the API function as needed
            console.log('Document updated:', response);
            if (response == "Success!") {
                setEdges([])
                fetchDataUntilChanged()
            } else {
                setTimeout(() => {
                    setLoading(false);
                    navigate(`/Details?id=${encodeURIComponent(response)}`);
                }, 3000);
            }
        } catch (error) {
            // Handle errors
            setLoading(false);
            console.error('Error updating document:', error);
            setErrorMessage('Failed to update document: ' + error);
        }
    };

    const handleAddProperty = () => {
        setEdges([...edges, { label: '', value: '' }]);
    };

    const handleRemoveProperty = (index) => {
        const newEdges = [...edges];
        newEdges.splice(index, 1);
        setEdges(newEdges);
    };

    const handlePropertyChange = (index, label, value) => {
        const newEdges = [...edges];
        newEdges[index] = { label, value };
        setEdges(newEdges);
    };

    return (
        <div style={{ textAlign: 'left', paddingTop: '60px' }}>
            {documentData && <h1>{title}</h1>}
            {documentData && <PreviewContent
                id={id}
                title={title}
            />}

            {documentData && <EditTable documentData={documentData} onDelete={onTableDelete} />}
            <input type="file" accept=".pdf,.doc,.docx,.txt,.png,.jpg" onChange={handleFileChange} />
            <div>
                <label>Title:</label>
                <input type="text" name="title" value={newTitle} onChange={handleTitleChange} />
            </div>

            <div>
                <h3>Properties:</h3>
                {edges.map((edge, index) => (
                    <div key={index}>
                        <PropertySelection
                            label={edge.label}
                            value={edge.value}
                            onChange={(label, value) => handlePropertyChange(index, label, value)}
                        />
                        <button onClick={() => handleRemoveProperty(index)}>Remove Property</button>
                    </div>
                ))}
                <button onClick={handleAddProperty}>Add Property</button>
            </div>
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <button onClick={handleSubmit} disabled={loading}>
                {loading ? 'Uploading...' : 'Upload'}
            </button>
            {loading && (
                <div>
                    <img src={loadingGif} alt="Loading..." style={{ height: '100px', width: '100px' }} />
                </div>
            )}

            <button className="btn btn-danger" disabled={loading} onClick={() => setShowDeleteModal(true)}>Delete</button>

            {showDeleteModal && (
                <DeleteCard
                    onCancel={() => setShowDeleteModal(false)}
                    versionId={documentData.documentProperties.versionId}
                    prevId={documentData.documentProperties.previousVersionId}
                    currId={documentData.documentProperties.id}
                    nextId={documentData.documentProperties.nextVersionId}
                    ownerId={('ownerId' in documentData.documentProperties) ? documentData.documentProperties.ownerId : ""}
                />
            )}
        </div>
    );
};

export default EditPage;
