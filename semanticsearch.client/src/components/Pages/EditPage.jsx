import React, { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { getDocument, deleteDocument, updateDocument } from '@api';
import DeleteCard from '@modules/DeleteCard';
import PreviewContent from '@modules/PreviewContent';
import PropertySelection from '@modules/PropertySelection';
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
    const { accounts, instance, inProgress } = useMsal();

    useEffect(() => {
        if (!documentData || inProgress === "none") {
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
                    setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
                }
            };
            fetchDocument();
            // Extract and set edges from oldData
        } else {
            if (!documentData.documentProperties) {
                // Update the state based on existing documentData
                setTitle(documentData.documentProperties.title);
            }
        }
    }, [id]);

    const onTableDelete = async () => {
        try {
            fetchDataUntilChanged();
        } catch (error) {
            console.error('Error fetching document:', error);
            setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
        }
    };

    const fetchDataUntilChanged = async () => {
        try {
            const newData = await getDocument(id, accounts, instance);
            if (JSON.stringify(newData) !== JSON.stringify(documentData)) {
                setDocumentData(newData);
                localStorage.setItem('documentData', JSON.stringify(newData));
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
            // Call the function to update the document
            const response = await updateDocument( newTitle, newFileData, documentData, accounts, instance, edges);
            // Handle the response from the API function as needed
            console.log('Document updated:', response);
            if (response == "Success!") {
                setEdges([])
                fetchDataUntilChanged()
            } else {
                setTimeout(() => {
                    navigate(`/Details?id=${encodeURIComponent(response)}`);
                }, 3000);
            }
        } catch (error) {
            // Handle errors
            console.error('Error updating document:', error);
            setErrorMessage('Failed to update document: ' + error.message);
        }
    };

    const handleDelete = async () => {
        try {
            var ownerId;
            // Find the ownerId to attach to the DeleteDocumentVersion call. Some documents do not have this property.
            if ('ownerId' in documentData.documentProperties) {
                ownerId = documentData.documentProperties.ownerId;
            }
            else {
                ownerId = '';
            }
            const response = await deleteDocument(id, documentData.documentProperties.previousVersionId,
                documentData.documentProperties.nextVersionId, ownerId, accounts, instance);
            if (response.status === 200) {
                setTimeout(() => {
                    navigate("/");
                }, 3000);
            } else {
                console.error('Error deleting document:', response.status);
                setErrorMessage('Error deleting document:', response.status);
                setShowDeleteModal(false);
            }
        } catch (error) {
            console.error('Error deleting document:', error);
            setErrorMessage(`Failed to Delete document with id '${id}': ${error.message}`);
            setShowDeleteModal(false);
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
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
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
            <button onClick={handleSubmit}>
                Upload
            </button>

            <button className="btn btn-danger" onClick={() => setShowDeleteModal(true)}>Delete</button>

            {showDeleteModal && (
                <DeleteCard
                    onCancel={() => setShowDeleteModal(false)}
                    onConfirm={handleDelete}
                />
            )}
        </div>
    );
};

export default EditPage;
