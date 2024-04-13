import React, { useState } from 'react';

const Pagination = ({ onPageChange, paginationDisabled }) => {
    const [loading, setLoading] = useState(false);

    const handlePageChange = async () => {
        try {
            setLoading(true);
            await onPageChange();
        } catch (error) {
            // Handle errors here
            console.error(error);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="pagination">
            <button disabled={loading || paginationDisabled} onClick={() => handlePageChange()}>
                {paginationDisabled ? 'No more Results' : (loading ? 'Loading...' : 'More results')}

            </button>
        </div>
    );
};

export default Pagination;
