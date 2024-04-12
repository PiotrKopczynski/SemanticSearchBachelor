import React, { useState, useEffect } from 'react';
import { getDocument, deleteDocument } from '@api';
import DeleteCard from '@modules/DeleteCard';
import { useParams, useNavigate } from 'react-router-dom';
import PreviewContent from '@modules/PreviewContent';

const DetailsPage = () => {
    const navigate = useNavigate();
    const [documentData, setDocumentData] = useState(null);
    const id = new URLSearchParams(location.search).get('id');
    const [errorMessage, setErrorMessage] = useState('');
    const [showDeleteModal, setShowDeleteModal] = useState(false);
    const [title, setTitle] = useState('');

    useEffect(() => {
        const fetchDocument = async () => {
            try {
                const data = await getDocument(id);
                setDocumentData(data);
                setTitle(data.documentProperties.title)
            } catch (error) {
                console.error('Error fetching document:', error);
                setErrorMessage(`Failed to get document with id '${id}': ${error.message}`);
            }
        };

        fetchDocument();
    }, [id]);


    const handleDelete = async () => {
        try {
            const response = await deleteDocument(id);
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

    const renderTableRows = (documentData) => {
        return Object.entries(documentData).map(([key, value]) => (
            <tr key={key}>
                <td>{key}</td>
                <td>{renderValue(value)}</td>
            </tr>
        ));
    };

    const renderValue = (value) => {
        if (Array.isArray(value)) {
            return value.join(', ');
        } else if (typeof value === 'object') {
            return Object.entries(value).map(([k, v]) => (
                <div key={k}>
                    <strong>{k}:</strong> {Array.isArray(v) ? v.join(', ') : v}
                </div>
            ));
        } else {
            return value;
        }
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

            <table className="details-table">
                <tbody>
                    {documentData &&
                        Object.entries(documentData).map(([section, data]) => (
                            <React.Fragment key={section}>
                                <tr>
                                    <th colSpan="2">{section}</th>
                                </tr>
                                {renderTableRows(data)}
                            </React.Fragment>
                        ))}
                </tbody>
            </table>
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

export default DetailsPage;
