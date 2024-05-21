import PropTypes from 'prop-types';
import { useState } from 'react';
import { deleteDocument, deleteAllDocumentsofVersion } from '@api';
import { useNavigate } from 'react-router-dom';
import { useMsal } from "@azure/msal-react";

const DeleteCard = ({ onCancel, versionId, prevId, currId, nextId, ownerId }) => {
    const navigate = useNavigate();
    const [isDeleting, setIsDeleting] = useState(false);
    const [isDeleted, setIsDeleted] = useState(false); // State to track deletion status
    const [errorMessage, setErrorMessage] = useState('');
    const { accounts, instance } = useMsal();

    const handleDelete = async (deleteAll) => {
        try {
            setIsDeleting(true);
            let response;
            if (deleteAll) {
                response = await deleteAllDocumentsofVersion(versionId, accounts, instance);
                console.log("Deleting all documents of version");
            } else {
                response = await deleteDocument(currId, prevId, nextId, ownerId, accounts, instance);
                console.log("Deleting single document");
            }
            if (response.status === 200) {
                setIsDeleted(true);
                setTimeout(() => {
                    navigate("/");
                }, 3000);
            } else {
                console.error('Error deleting document:', response.status);
                setErrorMessage(`Error deleting document: ${response.status}`);
            }
        } catch (error) {
            console.error('Error deleting document:', error);
            setErrorMessage(`Failed to Delete document: ${error.message}`);
        }
    };

    return (
        <div className="delete-card-overlay">
            {errorMessage && <p style={{ color: 'red' }}>{errorMessage}</p>}
            <div className="delete-card-modal">
                <div className="delete-card-modal-content">
                    <h2>Confirm Deletion</h2>
                    <p>Do You wish to Delete this version or all versions of the document?</p>
                    <div className="delete-card-modal-buttons">
                        <button className="btn btn-secondary" onClick={onCancel}>Cancel</button>
                        <button className="btn btn-danger" onClick={() => handleDelete(false)} disabled={isDeleting}>
                            {isDeleting ? 'Deleting...' : 'Delete this Document'}
                        </button>
                        <button className="btn btn-danger" onClick={() => handleDelete(true)} disabled={isDeleting}>
                            {isDeleting ? 'Deleting...' : 'Delete All Versions'}
                        </button>
                    </div>
                    {isDeleted && <p style={{ color: 'green' }}>File successfully deleted!</p>}
                </div>
            </div>
        </div>
    );
};

DeleteCard.propTypes = {
    onCancel: PropTypes.func.isRequired,
    versionId: PropTypes.string.isRequired,
    prevId: PropTypes.string.isRequired,
    currId: PropTypes.string.isRequired,
    nextId: PropTypes.string.isRequired,
    ownerId: PropTypes.string.isRequired,
};

export default DeleteCard;