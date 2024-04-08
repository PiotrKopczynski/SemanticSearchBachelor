import React from 'react';

const Pagination = ({ pageNumber, onPageChange, paginationDisabled }) => {
    const handlePageChange = (page) => {
        if (page !== pageNumber) {
            onPageChange(page);
        }
    };

    return (
        <div className="pagination">
            <button disabled={paginationDisabled} onClick={() => handlePageChange(pageNumber + 1)}>
                {paginationDisabled ? 'No more Results' : 'More results'}
            </button>
        </div>
    );
};

export default Pagination;
