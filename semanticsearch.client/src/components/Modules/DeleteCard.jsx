import React, { useState } from 'react';

const DeleteCard = ({ onCancel, onConfirm }) => {
    const [isDeleting, setIsDeleting] = useState(false);
    const [isDeleted, setIsDeleted] = useState(false); // State to track deletion status

    const handleConfirmClick = async () => {
        setIsDeleting(true);
        await onConfirm();
        setIsDeleted(true); // Set the deletion status to true after successful deletion
        setIsDeleting(false);
    };

    return (
        <div className="delete-card-overlay">
            <div className="delete-card-modal">
                <div className="delete-card-modal-content">
                    <h2>Confirm Deletion</h2>
                    <p>Are you sure you want to delete this item?</p>
                    <div className="delete-card-modal-buttons">
                        <button className="btn btn-secondary" onClick={onCancel}>Cancel</button>
                        <button className="btn btn-danger" onClick={handleConfirmClick} disabled={isDeleting}>
                            {isDeleting ? 'Deleting...' : 'Delete'}
                        </button>
                    </div>
                    {isDeleted && <p style={{ color: 'green' }}>File successfully deleted!</p>}
                </div>
            </div>
        </div>
    );
};

export default DeleteCard;
